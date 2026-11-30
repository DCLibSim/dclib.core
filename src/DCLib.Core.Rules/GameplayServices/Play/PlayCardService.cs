namespace DCLib.Core.Rules.GameplayServices.Play;

using AbilityActivationService.Activate;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Memory;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using InterruptiveHandler;
using Repositories.GameStateRepository;

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class PlayCardService
{
    private readonly IGameStateRepository gameStateRepository;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IMemoryService memoryService;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public PlayCardService(
        IGameStateRepository gameStateRepository,
        IAbilityActivateService abilityActivateService,
        IInterruptiveHandler interruptiveHandler,
        IQueryAbilityService queryAbilityService,
        IMemoryService memoryService,
        MoveZoneService moveZoneService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.gameStateRepository = gameStateRepository;
        this.abilityActivateService = abilityActivateService;
        this.interruptiveHandler = interruptiveHandler;
        this.queryAbilityService = queryAbilityService;
        this.memoryService = memoryService;
        this.moveZoneService = moveZoneService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    /// <summary>
    /// Whether the card can be played right now, so it can be offered to the player.
    /// A card whose cost is too high to pay can still be played when the pre-check abilities that would be triggered by playing it
    /// (<see cref="AbilityTypeModifier.PreCheck"/>, in both the <see cref="TriggerEvent.Played"/> and <see cref="TriggerEvent.PlayInterrupt"/> windows)
    /// reduce the paid cost enough.
    /// </summary>
    /// <param name="gameCard">The card to check.</param>
    /// <returns>If the card can be played.</returns>
    public bool CanPlay(GameCard gameCard)
    {
        if (queryCardService.CardIsPlayable(gameCard))
        {
            return true;
        }

        var memoryCost = gameCard.CardData.PlayCost;
        if (memoryCost < 0)
        {
            return false;
        }

        var player = queryCardService.GetController(gameCard);
        var playEvent = new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            TargetCards =
            [
                gameCard.GlobalId
            ],
            TargetPlayer = player,
            ReasonPlayer = player,
            EventReason = Reason.None,
        };
        var reduction = interruptiveHandler.GetPreCheckReducePaidCost(playEvent)
                        + interruptiveHandler.GetPreCheckReducePaidCost(playEvent with { TriggerEvent = TriggerEvent.PlayInterrupt });
        return reduction > 0 && gameStateRepository.CanPayCost(player, memoryCost - reduction);
    }

    public async Task<int> PlayCards(IEnumerable<GameCard> gameCards,
        Player playToField,
        Location? location = null,
        int? overrideMemoryCost = null,
        CancellationToken cancellationToken = default)
    {
        var successfulPlays = 0;
        var targets = new List<GameCharacterId>();
        // Materialised: creating the limbo characters below must not change which cards count as playable.
        var playableCards = gameCards.Where(CanPlay).ToList();
        if (playableCards.Count == 0)
        {
            return 0;
        }

        // Create characters in the playing zone, so we can add digivolution cards to the character.
        // The cards remain revealed in their source zones until the character enters the field.
        var associatedCharacters = playableCards
            .ToDictionary(c => c.GlobalId, c => moveZoneService.CreatePlayingCharacter(c, playToField));

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Played],
            TargetCards = [.. playableCards.Select(c => c.GlobalId)],
            TargetCharacters = associatedCharacters.Select(c => c.Value.CharacterIdentifier),
            TargetPlayer = playToField,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            EventReason = reason,
        };

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction)
        {
            moveZoneService.DiscardPlayingCharacters(associatedCharacters.Values);
            return 0;
        }

        var filteredTargetCards = eventProperties.TargetCards.Except(interruptResult.CancelledOnCards);
        var filteredTargetCharacters = eventProperties.TargetCharacters.Except(interruptResult.CancelledOnCharacters);
        var filteredAssociatedCharacters = associatedCharacters
            .Where(c => filteredTargetCards.Contains(c.Key) && filteredTargetCharacters.Contains(c.Value.CharacterIdentifier))
            .ToDictionary();
        var filteredEventProperties = eventProperties with
        {
            TargetCards = filteredAssociatedCharacters.Keys,
            TargetCharacters = filteredAssociatedCharacters.Values.Select(c => c.CharacterIdentifier),
        };

        // Characters that were cancelled on never get played.
        moveZoneService.DiscardPlayingCharacters(associatedCharacters
            .Where(c => !filteredAssociatedCharacters.ContainsKey(c.Key))
            .Select(c => c.Value));

        // Perform DigiXros and Assembly.
        var secondResult =
            await interruptiveHandler.TriggerInterruptiveAbilities(filteredEventProperties with { TriggerEvents = [TriggerEvent.PlayInterrupt] }, cancellationToken);
        if (secondResult.CancelAction)
        {
            moveZoneService.DiscardPlayingCharacters(associatedCharacters.Values);
            return 0;
        }
        
        filteredTargetCards = filteredTargetCards.Except(secondResult.CancelledOnCards);
        filteredTargetCharacters = filteredTargetCharacters.Except(secondResult.CancelledOnCharacters);
        filteredAssociatedCharacters = filteredAssociatedCharacters
            .Where(c => filteredTargetCards.Contains(c.Key) && filteredTargetCharacters.Contains(c.Value.CharacterIdentifier))
            .ToDictionary();
        filteredEventProperties = filteredEventProperties with
        {
            TargetCards = filteredAssociatedCharacters.Keys,
            TargetCharacters = filteredAssociatedCharacters.Values.Select(c => c.CharacterIdentifier),
        };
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
        var paidCost = memoryCost - interruptResult.ReducePaidCost - secondResult.ReducePaidCost;

        // Pay the memory cost.
        if (paidCost > 0 && !memoryService.PayCost(reasonPlayer ?? playToField, paidCost))
        {
            moveZoneService.DiscardPlayingCharacters(associatedCharacters.Values);
            return 0;
        }

        // Create new field characters.
        foreach (var character in filteredAssociatedCharacters)
        {
            moveZoneService.MoveCharacterBetweenField(character.Value, location ?? Location.BattleArea);
            successfulPlays++;
        }

        // Trigger on play abilities.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEventProperties, cancellationToken);
        return successfulPlays;
    }
}
