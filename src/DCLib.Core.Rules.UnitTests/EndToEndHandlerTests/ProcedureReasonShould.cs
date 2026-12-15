namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using Data;
using Data.Types;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DerivedQueryServices.Characters;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// Regression coverage for the reason of what a procedure does when a manual effect makes it happen.
/// Every scenario starts the effect the way a player does: the turn player chooses it from the Open Game State
/// in the Main Phase, and the game handler activates it.
/// </summary>
public sealed class ProcedureReasonShould
{
    private static readonly Player Player0 = new(0);
    private static readonly Player Player1 = new(1);

    [Fact]
    public async Task DrawPerformedByDigivolutionProcedure_IsAttributedToRuleRatherThanEffect()
    {
        // Requirement: a manual effect performs a digivolution procedure. What the procedure does while it
        // runs (drawing a card) is done by the procedure, a rule, and not by the effect that made it happen.
        var setup = CreateSetup();
        var (characterId, characterCard) = setup.PuzzleHandler.AddCharacterOnField(
            Player0, CreateDigimon("PROC-CHARACTER"), Location.BattleArea);
        var handler = setup.PuzzleHandler.AddCardToLocation(
            Player0, CreateDigimon("PROC-HANDLER"), Location.Hand);
        var drawnCard = setup.PuzzleHandler.AddCardToLocation(
            Player0, CreateDigimon("PROC-DRAW"), Location.Deck);

        var gameStateService = setup.GetRequiredService<IGameStateService>();

        // The procedure: digivolve from the hand onto the character, drawing a card as its operation.
        // CreateDigivolveAbility registers the procedure on its handler card.
        var procedureId = setup.CreateDigivolveAbility(
            handler,
            0,
            (_, _, targetCharacter, _, _) => targetCharacter == characterId,
            AbilityTypeModifier.Rule,
            TriggerEvent.Digivolved,
            Reason.NormalDigivolve);

        // The manual effect that makes the procedure happen.
        var performed = false;
        var effectId = CreateManualEffect(
            setup,
            characterCard,
            characterId,
            async () => performed = await gameStateService.PerformProcedure(
                Player0,
                handler,
                TriggerEvent.Digivolved,
                Reason.NormalDigivolve,
                targetCharacters: [characterId]));

        var digivolveEvents = ObserveEvent(setup, TriggerEvent.Digivolved);
        var drawEvents = ObserveEvent(setup, TriggerEvent.Draw);

        var offered = await ActivateFromOpenGameState(setup, effectId);

        Assert.Contains(offered, action => action is ManualAbilityAction manual && manual.AbilityId == effectId);
        Assert.True(performed);
        Assert.Equal(Location.Hand, setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(drawnCard));

        // The digivolution records what caused it: the manual effect.
        AssertRaised(digivolveEvents, Reason.Effect | Reason.NormalDigivolve | Reason.Digivolve, effectId);

        // The draw is done by the procedure, a rule, whose reason modifier says which kind of procedure it is.
        // The manual effect that forced the procedure is not the reason for it.
        AssertRaised(drawEvents, Reason.Rule | Reason.NormalDigivolve | Reason.Digivolve, procedureId);
    }

    [Fact]
    public async Task AttackDeclaredByEffect_SuspensionIsARuleAndAttackTriggerIsGivenTheEffect()
    {
        // Requirement: a manual effect declares an attack.
        //  - What comes back from the attacker suspending to pay for the attack is Reason.Rule, with no ability.
        //  - What triggers on the attack is given Reason.Effect, with the manual effect as the reason ability.
        var setup = CreateSetup();
        var (attackerId, attackerCard) = setup.PuzzleHandler.AddCharacterOnField(
            Player0, CreateDigimon("EFFECT-ATTACKER"), Location.BattleArea);
        var (targetId, _) = setup.PuzzleHandler.AddCharacterOnField(
            Player1, CreateDigimon("EFFECT-ATTACK-TARGET"), Location.BattleArea);

        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();

        var attackEvents = ObserveEvent(setup, TriggerEvent.AttackDeclaration);
        var suspensionEvents = ObserveEvent(setup, TriggerEvent.Suspended);

        var effectId = CreateManualEffect(
            setup,
            attackerCard,
            attackerId,
            async () => await gameStateService.DeclareAttack(attackerId, targetId));

        var offered = await ActivateFromOpenGameState(setup, effectId);

        Assert.Contains(offered, action => action is ManualAbilityAction manual && manual.AbilityId == effectId);
        Assert.Equal(attackerId, gameStateService.GetAttackingCharacter());
        Assert.Equal(Position.Suspended, queryCharacterService.GetCharacter(attackerId).Suspended);

        // Something that triggers on the attack is given the effect as the reason.
        AssertRaised(attackEvents, Reason.Effect, effectId);

        // The suspension to pay for the attack is a rule, and no ability is its reason.
        AssertRaised(suspensionEvents, Reason.Rule, null);
    }

    /// <summary>
    /// Sets up a duel in the Main Phase action step, with the turn player ready to choose from the Open Game State.
    /// </summary>
    private static PuzzleHandlerMockCreation CreateSetup()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.SetMemory(Player0, 10);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        return setup;
    }

    /// <summary>
    /// Has the turn player choose the manual ability from the Open Game State, and lets the game handler activate it.
    /// </summary>
    /// <returns>The actions the turn player was offered.</returns>
    private static async Task<IReadOnlyList<IGameStateAction>> ActivateFromOpenGameState(
        PuzzleHandlerMockCreation setup,
        AbilityId abilityId)
    {
        IReadOnlyList<IGameStateAction> offered = [];
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                offered = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var chosen = offered.OfType<ManualAbilityAction>().FirstOrDefault(action => action.AbilityId == abilityId) as IGameStateAction;
                return Task.FromResult(chosen ?? new PassTurnAction());
            });

        await setup.PuzzleHandler.HandleAsync();
        return offered;
    }

    private static AbilityId CreateManualEffect(
        PuzzleHandlerMockCreation setup,
        GameCardId topCard,
        GameCharacterId character,
        Func<Task> operation)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var effectId = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(effectId, AbilityType.Manual);
        abilityService.SetActivation(effectId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(
            effectId,
            async (_, _, _, _, _, _, _, _) =>
            {
                await operation();
                return 1;
            });
        abilityService.RegisterAbility(effectId, character);
        return effectId;
    }

    /// <summary>
    /// A reason and reason ability that an event was raised with, as a triggered ability is given them.
    /// </summary>
    private sealed record RaisedEvent(AbilityId? ReasonAbility, Reason Reason);

    /// <summary>
    /// Registers a triggered ability, that triggers for the event wherever it happens on the field, and records what each event was raised with.
    /// </summary>
    private static List<RaisedEvent> ObserveEvent(PuzzleHandlerMockCreation setup, TriggerEvent triggerEvent)
    {
        var raisedEvents = new List<RaisedEvent>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(new GameCardId());
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityService.SetEvent(abilityId, triggerEvent);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, reasonAbility, reason, _) =>
        {
            // A condition checked without an event is given no reason, which says nothing about the event.
            if (reason != Reason.None)
            {
                raisedEvents.Add(new RaisedEvent(reasonAbility, reason));
            }

            return true;
        });
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(abilityId, Player0);
        return raisedEvents;
    }

    /// <summary>
    /// Asserts the event was raised at least once, and that every time it was raised it had the expected reason and reason ability.
    /// </summary>
    private static void AssertRaised(IReadOnlyCollection<RaisedEvent> raisedEvents, Reason expectedReason, AbilityId? expectedReasonAbility)
    {
        // Assert.All passes for nothing at all, so make sure the event happened.
        Assert.NotEmpty(raisedEvents);
        Assert.All(raisedEvents, raised =>
        {
            Assert.Equal(expectedReason, raised.Reason);
            Assert.Equal(expectedReasonAbility, raised.ReasonAbility);
        });
    }

    private static Card CreateDigimon(string setId) => new()
    {
        SetId = setId,
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 0,
        Dp = 3000,
    };
}
