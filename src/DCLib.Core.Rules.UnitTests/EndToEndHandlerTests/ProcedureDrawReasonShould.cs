namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using AtomicActions.Move;
using Data;
using Data.Types;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.DerivedAbilityServices.Activate;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DerivedQueryServices.Characters;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// Regression coverage for a draw performed as part of a rules procedure.
/// The draw must be attributed to the procedure's rules context, not to the
/// effect which happened to initiate the procedure.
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

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityActivateService = setup.GetRequiredService<IAbilityActivateService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();

        Reason? executingReasonDuringProcedure = null;
        Reason? reasonGivenToProcedureOperation = null;

        // The procedure: digivolve from the hand onto the character, drawing a card as its operation.
        var procedureId = abilityService.CreateAbility(handler);
        abilityService.SetAbilityType(procedureId, AbilityType.Procedure);
        abilityService.SetEvent(procedureId, TriggerEvent.Digivolved);
        abilityService.SetReasonModifier(procedureId, Reason.NormalDigivolve);
        abilityService.SetLocation(procedureId, Location.Hand);
        abilityService.SetTargetLocation(procedureId, Location.BattleArea, Location.Unknown);
        abilityService.SetCondition(procedureId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(procedureId, (_, _, targetCharacter, _, _) => targetCharacter == characterId);
        abilityService.SetValue(procedureId, (_, _, _, _, _, _) => 0);
        abilityService.SetOperation(procedureId, (_, user, _, _, _, _, operationReason, _) =>
        {
            var (_, _, executingReason) = abilityActivateService.GetExecutingReasonProperties();
            executingReasonDuringProcedure = executingReason;
            reasonGivenToProcedureOperation = operationReason;
            moveZoneService.DrawCards(user, 1);
            return Task.FromResult(1);
        });
        abilityService.RegisterAbility(procedureId, handler);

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

        var offered = await ActivateFromOpenGameState(setup, effectId);

        Assert.Contains(offered, action => action is ManualAbilityAction manual && manual.AbilityId == effectId);
        Assert.True(performed);
        Assert.Equal(Location.Hand, setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(drawnCard));

        // The procedure is a rule, and its reason modifier says which kind of procedure it is.
        Assert.Equal(Reason.Rule | Reason.NormalDigivolve, executingReasonDuringProcedure);
        Assert.False(executingReasonDuringProcedure!.Value.HasFlag(Reason.Effect));
        Assert.Equal(Reason.Rule | Reason.NormalDigivolve, reasonGivenToProcedureOperation);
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

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();

        // Triggers receive the event's reason when the event is raised and their condition is checked.
        var attackEvents = new List<(AbilityId? ReasonAbility, Reason Reason)>();
        var suspensionEvents = new List<(AbilityId? ReasonAbility, Reason Reason)>();
        CreateTriggeredAbility(setup, attackerCard, attackerId, TriggerEvent.AttackDeclaration, attackEvents);
        CreateTriggeredAbility(setup, attackerCard, attackerId, TriggerEvent.Suspended, suspensionEvents);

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
        Assert.NotEmpty(attackEvents);
        Assert.All(attackEvents, raised =>
        {
            Assert.Equal(Reason.Effect, raised.Reason);
            Assert.Equal(effectId, raised.ReasonAbility);
        });

        // The suspension to pay for the attack is a rule, and no ability is its reason.
        Assert.NotEmpty(suspensionEvents);
        Assert.All(suspensionEvents, raised =>
        {
            Assert.Equal(Reason.Rule, raised.Reason);
            Assert.Null(raised.ReasonAbility);
        });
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

    private static void CreateTriggeredAbility(
        PuzzleHandlerMockCreation setup,
        GameCardId topCard,
        GameCharacterId character,
        TriggerEvent triggerEvent,
        List<(AbilityId? ReasonAbility, Reason Reason)> raisedEvents)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, triggerEvent);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, reasonAbility, reason, _) =>
        {
            // A condition checked without an event is given no reason, which says nothing about the event.
            if (reason != Reason.None)
            {
                raisedEvents.Add((reasonAbility, reason));
            }

            return true;
        });
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(abilityId, character);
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
