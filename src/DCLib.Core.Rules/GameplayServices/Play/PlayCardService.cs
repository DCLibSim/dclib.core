namespace DCLib.Core.Rules.GameplayServices.Play;

using System;
using AbilityActivationService.Activate;
using Abstractions.Exceptions;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Memory;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class PlayCardService
{
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IMemoryService memoryService;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public PlayCardService(
        IAbilityActivateService abilityActivateService,
        IQueryAbilityService queryAbilityService,
        IMemoryService memoryService,
        MoveZoneService moveZoneService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.abilityActivateService = abilityActivateService;
        this.queryAbilityService = queryAbilityService;
        this.memoryService = memoryService;
        this.moveZoneService = moveZoneService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public async Task<int> PlayCards(IEnumerable<GameCard> gameCards, Player reasonPlayer, Player playToField, Location? location = null, bool? ignoreMemoryCost = false, CancellationToken cancellationToken = default)
    {
        var reasonAbility = abilityActivateService.GetCurrentlyActivatingAbility();
        var successfulPlays = 0;
        var targets = new List<GameCharacterId>();
        var playableCards = gameCards.Where(queryCardService.CardIsPlayable);
        if (!playableCards.Any())
        {
            return 0;
        }

        var totalMemoryCost = playableCards.Sum(c => queryCardService.GetCardPlayCost(c) ?? 0);

        // TODO: Trigger immediate effects.

        // TODO: Resolve immediate effects.

        // TODO: Perform DigiXros and/or Assembly to reduce play cost.

        // Pay memory cost, if the memory cost is not ignored.
        if (ignoreMemoryCost != true && !memoryService.PayCost(reasonPlayer, Math.Max(0, totalMemoryCost)))
        {
            // Because the cost was not successfully paid, cancel the entire action and do not play any cards.
            return 0;
        }

        // Create new field characters.
        foreach (var gameCard in playableCards)
        {
            // Check that no effects are currently preventing playing of this card.
            
            // Play the card to a location.
            var character = moveZoneService.CreateCharacter(gameCard, reasonPlayer, location ?? Location.BattleArea)
                ?? throw new InvalidGameOperationException($"Failed to create character from card {gameCard.GlobalId}.");

            // Increment the cards played by this action.
            targets.Add(character.CharacterIdentifier);
            successfulPlays++;
        }

        // Trigger on play abilities.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = playToField,
            TargetCards = gameCards.Select(c => c.GlobalId),
            TargetCharacters = targets,
            EventReason = queryAbilityService.GetEventReasonForAbility(reasonAbility)
        }, cancellationToken);

        return successfulPlays;
    }
}
