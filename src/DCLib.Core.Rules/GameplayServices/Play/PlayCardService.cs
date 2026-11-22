namespace DCLib.Core.Rules.GameplayServices.Play;

using System;
using AbilityActivationService.Activate;
using Abstractions.Exceptions;
using DCLib.Core.Rules.AbilityStateServices.AbilityStep;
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

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class PlayCardService
{
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IAbilityStepService abilityStepService;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IMemoryService memoryService;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public PlayCardService(
        IAbilityActivateService abilityActivateService,
        IAbilityStepService abilityStepService,
        IInterruptiveHandler interruptiveHandler,
        IQueryAbilityService queryAbilityService,
        IMemoryService memoryService,
        MoveZoneService moveZoneService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.abilityActivateService = abilityActivateService;
        this.abilityStepService = abilityStepService;
        this.interruptiveHandler = interruptiveHandler;
        this.queryAbilityService = queryAbilityService;
        this.memoryService = memoryService;
        this.moveZoneService = moveZoneService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    /// <summary>
    /// Records cards to be played later as part of a merged step execution, instead of playing them now.
    /// Nothing is validated, paid or triggered by recording.
    /// </summary>
    /// <param name="gameCards">The cards to play when the steps are executed.</param>
    /// <param name="playToField">The player whose field the cards are played to.</param>
    /// <param name="location">The location to create the characters in, or the default if <c>null</c>.</param>
    /// <param name="overrideMemoryCost">If given, this total memory cost replaces the cards' play cost.</param>
    /// <exception cref="InvalidGameOperationException">No ability is currently activating to own the step.</exception>
    public void AddPlayStep(
        IEnumerable<GameCard> gameCards,
        Player playToField,
        Location? location = null,
        int? overrideMemoryCost = null)
    {
        var owner = abilityActivateService.GetCurrentlyActivatingAbility()
            ?? throw new InvalidGameOperationException("A play step can only be recorded while an ability is activating.");

        abilityStepService.AddStep(
            owner.AbilityIdentifier,
            AbilityStep.ForPlay(gameCards.Select(c => c.GlobalId), playToField, location, overrideMemoryCost));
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
        var playableCards = gameCards.Where(queryCardService.CardIsPlayable).ToList();
        if (playableCards.Count == 0)
        {
            return 0;
        }

        // Create characters in the playing zone, so we can add digivolution cards to the character.
        // The cards themselves do not move until the character enters the field, so any play that does not go ahead
        // only has to discard these characters and every card is still where it started.
        var associatedCharacters = playableCards
            .ToDictionary(c => c.GlobalId, c => moveZoneService.CreateCharacter(c, playToField, Location.Playing));

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var eventProperties = new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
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
            await interruptiveHandler.TriggerInterruptiveAbilities(filteredEventProperties with { TriggerEvent = TriggerEvent.PlayInterrupt }, cancellationToken);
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
