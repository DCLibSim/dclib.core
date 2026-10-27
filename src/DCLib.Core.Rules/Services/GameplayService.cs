namespace DCLib.Core.Rules.Services;

using System;
using Ability;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using AtomicActions;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using Models;

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class GameplayService
{
    private readonly IQueryCardService queryCardService;
    private readonly QueryCharacterService queryCharacterService;
    private readonly IGameStateService gameStateService;
    private readonly IAbilityService abilityService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly MoveZoneService moveZoneService;

    public GameplayService(
        IQueryCardService queryCardService,
        QueryCharacterService queryCharacterService,
        IGameStateService gameStateService,
        IAbilityService abilityService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        MoveZoneService moveZoneService)
    {
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.gameStateService = gameStateService;
        this.abilityService = abilityService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.moveZoneService = moveZoneService;
    }
    
    public int PlayCards(IEnumerable<GameCard> gameCards, Player reasonPlayer, Player playToField, Location? location = null, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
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
        if (ignoreMemoryCost != true && !gameStateService.PayCost(reasonPlayer, Math.Max(0, totalMemoryCost)))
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
                ?? throw new InvalidOperationException($"Failed to create character from card {gameCard.GlobalId}.");

            // Increment the cards played by this action.
            targets.Add(character.CharacterIdentifier);
            successfulPlays++;
        }

        // Trigger on play abilities.
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = playToField,
            TargetCards = gameCards.Select(c => c.GlobalId),
            TargetCharacters = targets,
            EventReason = GetEventReasonForAbility(reasonAbility)
        });

        return successfulPlays;
    }

    private Reason GetEventReasonForAbility(RegisteredAbility? reasonAbility)
    {
        // If there is no ability specified, default to Rule to preserve existing behaviour.
        // Some callers may return a default/empty AbilityId (struct default) which has an underlying Guid.Empty.
        // Treat such values as "no ability" as well.
        if (reasonAbility is null)
        {
            return Reason.Rule;
        }

        var modifier = abilityService.GetAbilityTypeModifier(reasonAbility);
        return (modifier & AbilityTypeModifier.Rule) > 0 ? Reason.Rule : Reason.Effect;
    }
}
