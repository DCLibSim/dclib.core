namespace DCLib.Core.Rules.GameplayServices.Play;

using AbilityStateServices.Immediate;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Memory;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DerivedAbilityServices.Activate;
using InterruptiveHandler;
using Models;
using Repositories.GameCharacterRepository;
using Repositories.GameStateRepository;

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class PlayCardService
{
    private readonly IGameCharacterRepository characterRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IImmediateAbilityService immediateAbilityService;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IMemoryService memoryService;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryCardService queryCardService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public PlayCardService(
        IGameCharacterRepository characterRepository,
        IGameStateRepository gameStateRepository,
        IAbilityActivateService abilityActivateService,
        IInterruptiveHandler interruptiveHandler,
        IImmediateAbilityService immediateAbilityService,
        IQueryAbilityService queryAbilityService,
        IMemoryService memoryService,
        MoveZoneService moveZoneService,
        IQueryCardService queryCardService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.characterRepository = characterRepository;
        this.gameStateRepository = gameStateRepository;
        this.abilityActivateService = abilityActivateService;
        this.immediateAbilityService = immediateAbilityService;
        this.interruptiveHandler = interruptiveHandler;
        this.queryAbilityService = queryAbilityService;
        this.memoryService = memoryService;
        this.moveZoneService = moveZoneService;
        this.queryCardService = queryCardService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }
    
    public bool CanPlayCards(IEnumerable<GameCard> gameCards, Player playToField, Location? location = null, int? overrideMemoryCost = null, RegisteredAbility? reasonAbility = null)
    {
        // If a memory cost is provided to override, we use that instead of getting the total play cost of all cards.
        var cardsWithCosts = gameCards.Select(queryCardService.GetCardPlayCost);
        if (cardsWithCosts.Any(c => c is null))
        {
            // One or more of the cards has no play cost, and cannot be played.
            return false;
        }
        
        // TODO: Check against the applied effects to see if any of the cards are prevented from being played.
        
        // Get the total memory cost to play all cards, or use the override if provided.
        var memoryCost = overrideMemoryCost ?? gameCards
            .Select(queryCardService.GetCardPlayCost)
            .OfType<int>()
            .Sum();

        if (gameStateRepository.CanPayCost(playToField, memoryCost))
        {
            // To avoid doing an expensive check for pre-check abilities, if the player can already pay the cost, we can just return true here.
            return true;
        }
        
        // Get the total maximum memory cost reduction available for all cards being played.
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Played, TriggerEvent.PlayInterrupt],
            TargetCards = [.. gameCards.Select(c => c.GlobalId)],
            TargetPlayer = playToField,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is not null ? queryAbilityService.GetHandlerPlayer(reasonAbility) : null,
            EventReason = queryAbilityService.GetEventReasonForAbility(reasonAbility),
        };
        
        var preCheckReduction = GetPreCheckMemoryCostReduction(eventProperties);
        return gameStateRepository.CanPayCost(playToField, memoryCost - preCheckReduction);
    }

    public async Task<int> PlayCards(IEnumerable<GameCard> gameCards,
        Player playToField,
        Location? location = null,
        int? overrideMemoryCost = null,
        CancellationToken cancellationToken = default)
    {
        var successfulPlays = 0;
        var playableCards = gameCards
            .Where(queryCardService.CardIsPlayable)
            .Where(c => !moveZoneService.IsTopCardOnField(c.GlobalId))
            .ToList();
        if (playableCards.Count == 0)
        {
            // If there are no playable cards, we return early as a guard clause to avoid doing any further work.
            return 0;
        }

        // Create characters in the playing zone, so we can add digivolution cards to the character.
        // The cards remain revealed in their source zones until the character enters the field.
        var associatedCharacters = playableCards
            .ToDictionary(c => c.GlobalId, c => moveZoneService.CreatePlayingCharacter(c, playToField));

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Played],
            TargetCards = [.. gameCards.Select(c => c.GlobalId)],
            TargetCharacters = associatedCharacters.Select(c => c.Value.Id),
            TargetPlayer = playToField,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            EventReason = reason,
        };

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // As the playing has been cancelled, the playing fails and the playing characters are discarded.
            moveZoneService.DiscardPlayingCharacters(associatedCharacters.Values);
            return 0;
        }

        // Filter out the targets that were cancelled by the interruptive abilities.
        // If a card was cancelled, the associated character is also cancelled, and vice versa.
        var filteredTargetCards = eventProperties.TargetCards.Except(interruptResult.CancelledOnCards);
        var filteredTargetCharacters = eventProperties.TargetCharacters.Except(interruptResult.CancelledOnCharacters);
        var filteredAssociatedCharacters = associatedCharacters
            .Where(c => filteredTargetCards.Contains(c.Key) && filteredTargetCharacters.Contains(c.Value.Id))
            .ToDictionary();

        // Characters that were cancelled on never get played.
        moveZoneService.DiscardPlayingCharacters(associatedCharacters
            .Where(c => !filteredAssociatedCharacters.ContainsKey(c.Key))
            .Select(c => c.Value));
        
        if (filteredAssociatedCharacters.Count == 0)
        {
            // Every card was cancelled by the interrupts, so there is nothing left to pay for or play.
            return 0;
        }
        
        // Perform DigiXros and Assembly, passing on the reduction the first window gave because the handler discards the first window's information
        // once it has finished, and DigiXros needs to know how far the cost has already come down to decide whether it is mandatory.
        // Playing a card is the only time a second interruptive window triggers, as DigiXros and Assembly have a different timing from other interrupts.
        var filteredEventProperties = eventProperties with
        {
            TargetCards = filteredAssociatedCharacters.Keys,
            TargetCharacters = filteredAssociatedCharacters.Values.Select(c => c.Id),
        };
        var secondResult =
            await interruptiveHandler.TriggerInterruptiveAbilities(filteredEventProperties with { TriggerEvents = [TriggerEvent.PlayInterrupt] },
                cancellationToken,
                interruptResult.ReducePaidCost);
        if (secondResult.CancelAction)
        {
            // As the playing has been cancelled, the playing fails and the playing characters are discarded.
            moveZoneService.DiscardPlayingCharacters(associatedCharacters.Values);
            return 0;
        }
        
        // Filter out the targets that were cancelled by the second interruptive abilities.
        // If a card was cancelled, the associated character is also cancelled, and vice versa.
        filteredTargetCards = filteredTargetCards.Except(secondResult.CancelledOnCards);
        filteredTargetCharacters = filteredTargetCharacters.Except(secondResult.CancelledOnCharacters);
        filteredAssociatedCharacters = filteredAssociatedCharacters
            .Where(c => filteredTargetCards.Contains(c.Key) && filteredTargetCharacters.Contains(c.Value.Id))
            .ToDictionary();
        filteredEventProperties = filteredEventProperties with
        {
            TargetCards = filteredAssociatedCharacters.Keys,
            TargetCharacters = filteredAssociatedCharacters.Values.Select(c => c.Id),
        };
        
        // Characters that were cancelled on never get played.
        moveZoneService.DiscardPlayingCharacters(associatedCharacters
            .Where(c => !filteredAssociatedCharacters.ContainsKey(c.Key))
            .Select(c => c.Value));
        if (filteredAssociatedCharacters.Count == 0)
        {
            // Every card was cancelled by the interrupts, so there is nothing left to pay for or play.
            return 0;
        }

        // Gets the total play cost to play for all cards.
        var memoryCost = overrideMemoryCost ?? filteredTargetCards
            .Select(queryCardService.GetCardById)
            .Sum(c => queryCardService.GetCardPlayCost(c) ?? 0);
        
    // Subtract each window's own reduction, not the carried total, because the carried total is only for abilities to read and would count the first window twice.
        var paidCost = memoryCost - interruptResult.ReducePaidCost - secondResult.ReducePaidCost;

        // Paying and entering the field are done by the rules, for the player the cards are played for, even if an effect told them to be played.
        // The event below keeps the effect as its reason, as it records what caused the play.
        abilityActivateService.SetExecutingProcedure(TriggerEvent.Played, playToField);
        try
        {
            // Pay the memory cost.
            if (paidCost > 0 && !memoryService.PayCost(playToField, paidCost))
            {
                // As the cost cannot be paid, the playing fails and the playing characters are discarded.
                moveZoneService.DiscardPlayingCharacters(associatedCharacters.Values);
                return 0;
            }

            // Create new field characters.
            foreach (var character in filteredAssociatedCharacters)
            {
                moveZoneService.MoveCharacterBetweenField(character.Value, location ?? Location.BattleArea);

                // A character put onto the field by the play rules cannot attack in the turn it was played in.
                // The turn is on the character, so digivolving it does not clear it.
                characterRepository.SetTurnPlayed(character.Value.Id, gameStateRepository.GetTurnCount());
                successfulPlays++;
            }
        }
        finally
        {
            abilityActivateService.SetProcedureAsFinished();
        }

        // Trigger on play abilities.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEventProperties, cancellationToken);
        return successfulPlays;
    }
    
    private int GetPreCheckMemoryCostReduction(EventProperties eventProperties)
    {
        // In order to find the memory cost reduction available for a play/procedure, we need to do a check against the pre-check immediate abilities.
        var preCheckAbilities = immediateAbilityService.GetTriggeredImmediateAbilities(eventProperties)
            .Where(a => a.AbilityTypeModifier.HasFlag(AbilityTypeModifier.PreCheck))
            // For a pre-check we need to make sure the activation condition is also satisfied, as the pre-check is only valid if the ability can be activated.
            .Where(a => queryAbilityService.IsSatisfyActivationCondition(a, eventProperties))
            .Where(a => a.Value is not null)
            .ToList();
        
        return preCheckAbilities.Sum(GetPreCheckValueResult);

        int GetPreCheckValueResult(RegisteredAbility registeredAbility)
        {
            if (registeredAbility.Value is null)
            {
                // If there is no value, the ability itself is suggesting no effective change to the paid cost, so we return 0.
                return 0;
            }

            // Get the maximum value, as this is a pre-check to check whether playing is possible at all.
            // If it is possible under certain conditions, the mandatory when and operations of the ability will handle those cases.
            var maxTargetCardValue = eventProperties.TargetCards.Any()
                ? eventProperties.TargetCards.Max(c => registeredAbility.Value(
                    registeredAbility.AbilityIdentifier,
                    c,
                    null,
                    eventProperties.TargetPlayer,
                    eventProperties.ReasonAbility,
                    eventProperties.EventReason))
                : 0;
            var maxTargetCharacterValue = eventProperties.TargetCharacters.Any()
                ? eventProperties.TargetCharacters.Max(c => registeredAbility.Value(
                    registeredAbility.AbilityIdentifier,
                    null,
                    c,
                    eventProperties.TargetPlayer,
                    eventProperties.ReasonAbility,
                    eventProperties.EventReason))
                : 0;
            return Math.Max(maxTargetCardValue, maxTargetCharacterValue);
        }
    }
}
