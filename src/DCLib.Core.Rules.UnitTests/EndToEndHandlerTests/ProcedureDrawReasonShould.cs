namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.CharacterService;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using Data;
using Data.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.DerivedAbilityServices.Activate;
using DCLib.Core.Rules.GameplayServices.Procedure;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DerivedQueryServices.Characters;
using Mocking;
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
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(Player0, 10);

        var (character, _) = setup.PuzzleHandler.AddCharacterOnField(
            Player0, CreateDigimon("PROC-CHARACTER"), Location.BattleArea);
        var digivolutionCard = setup.PuzzleHandler.AddCardToLocation(
            Player0, CreateDigimon("PROC-DIGIVOLUTION"), Location.Hand);
        var drawnCard = setup.PuzzleHandler.AddCardToLocation(
            Player0, CreateDigimon("PROC-DRAW"), Location.Deck);

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityActivateService = setup.GetRequiredService<IAbilityActivateService>();

        // This represents the effect which caused the procedure to be performed. Its reason must not
        // leak into the rules procedure's own actions.
        var initiatingEffectId = abilityService.CreateAbility(digivolutionCard);
        abilityService.SetAbilityType(initiatingEffectId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(initiatingEffectId, AbilityTypeModifier.None);
        abilityService.SetEvent(initiatingEffectId, TriggerEvent.None);
        abilityService.SetCondition(initiatingEffectId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(initiatingEffectId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityService.RegisterAbility(initiatingEffectId, digivolutionCard);
        var initiatingEffect = queryAbilityService.GetRegisteredAbilityById(initiatingEffectId);
        Assert.True(abilityRepository.SetActivating(initiatingEffect, true));

        Reason? observedDrawReason = null;

        // The procedure's operation draws a card. Observe the active reason at the exact point
        // the draw is requested; it should be the procedure's Rule context, not the initiating Effect.
        var procedureId = abilityService.CreateAbility(digivolutionCard);
        abilityService.SetAbilityType(procedureId, AbilityType.Procedure);
        abilityService.SetEvent(procedureId, TriggerEvent.Digivolved);
        abilityService.SetReasonModifier(procedureId, Reason.NormalDigivolve);
        abilityService.SetLocation(procedureId, Location.Hand);
        abilityService.SetTargetLocation(procedureId, Location.BattleArea, Location.Unknown);
        abilityService.SetCondition(procedureId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(procedureId, (_, _, targetCharacter, _, _) => targetCharacter == character);
        abilityService.SetValue(procedureId, (_, _, _, _, _, _) => 0);
        abilityService.SetOperation(procedureId, (_, user, _, _, _, _, _) =>
        {
            var (_, _, reason) = abilityActivateService.GetExecutingReasonProperties();
            observedDrawReason = reason;
            moveZoneService.DrawCards(user, 1);
            return Task.FromResult(1);
        });
        abilityService.RegisterAbility(procedureId, digivolutionCard);

        var registeredProcedure = queryAbilityService.GetRegisteredAbilityById(procedureId);
        var result = await setup.GetRequiredService<IProcedureActionService>().PerformProcedure(
            registeredProcedure,
            [],
            [character]);

        Assert.True(result);
        Assert.Equal(Location.Hand, setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(drawnCard));
        // The procedure is a rule, and its reason modifier says which kind of procedure it is.
        Assert.Equal(Reason.Rule | Reason.NormalDigivolve, observedDrawReason);
        Assert.False(observedDrawReason!.Value.HasFlag(Reason.Effect));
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
    
    [Fact]
    public async Task EffectDeclaredAttack_AttackTriggerUsesEffectReasonAndSuspensionTriggerUsesRuleReason()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var attacker = AddDigimon(setup, Player0, "EFFECT-ATTACKER");
        var target = AddDigimon(setup, Player1, "EFFECT-ATTACK-TARGET");

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var abilityActivateService = setup.GetRequiredService<IAbilityActivateService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();

        Reason? attackReason = null;
        Reason? suspensionReason = null;
        AbilityId? attackReasonAbility = null;
        AbilityId? suspensionReasonAbility = null;

        // Attack declaration trigger.
        var attackTriggerId = abilityService.CreateAbility(attacker.TopCard);
        abilityService.SetAbilityType(attackTriggerId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(attackTriggerId, AbilityTypeModifier.Character);
        abilityService.SetEvent(attackTriggerId, TriggerEvent.AttackDeclaration);
        abilityService.SetCondition(attackTriggerId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(
            attackTriggerId,
            (_, _, _, _, _, _, _) =>
            {
                var (reasonAbility, _, reason) =
                    abilityActivateService.GetExecutingReasonProperties();

                attackReason = reason;
                attackReasonAbility = reasonAbility?.AbilityIdentifier;
                return Task.FromResult(1);
            });
        abilityService.RegisterAbility(attackTriggerId, attacker.TopCard);

        // Suspension trigger.
        var suspensionTriggerId = abilityService.CreateAbility(attacker.TopCard);
        abilityService.SetAbilityType(suspensionTriggerId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(suspensionTriggerId, AbilityTypeModifier.Character);
        abilityService.SetEvent(suspensionTriggerId, TriggerEvent.Suspended);
        abilityService.SetCondition(suspensionTriggerId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(
            suspensionTriggerId,
            (_, _, _, _, _, _, _) =>
            {
                var (reasonAbility, _, reason) =
                    abilityActivateService.GetExecutingReasonProperties();

                suspensionReason = reason;
                suspensionReasonAbility = reasonAbility?.AbilityIdentifier;
                return Task.FromResult(1);
            });
        abilityService.RegisterAbility(suspensionTriggerId, attacker.TopCard);

        // Effect declaring the attack.
        var effectId = CreateEffect(
            setup,
            attacker.TopCard,
            async () =>
            {
                await gameStateService.DeclareAttack(attacker.CharacterIdentifier, target.CharacterIdentifier);
                return 1;
            });

        var result = await abilityActivateService.ActivateAbility(
            queryAbilityService.GetRegisteredAbilityById(effectId));

        Assert.True(result);

        Assert.Equal(Reason.Effect, attackReason);
        Assert.Equal(effectId, attackReasonAbility);

        Assert.Equal(Reason.Rule, suspensionReason);
        Assert.NotEqual(effectId, suspensionReasonAbility);

        Assert.Equal(attacker.CharacterIdentifier, gameStateService.GetAttackingCharacter());

        Assert.Equal(Position.Suspended, attacker.Suspended);
    }

    private static GameCharacter AddDigimon(PuzzleHandlerMockCreation setup, Player player, string setId)
    {
        var (characterId, _) = setup.PuzzleHandler.AddCharacterOnField(player, CreateDigimon(setId), Location.BattleArea);
        return setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId);
    }

    private static AbilityId CreateEffect(
        PuzzleHandlerMockCreation setup,
        GameCardId handler,
        Func<Task<int>> operation)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var effectId = abilityService.CreateAbility(handler);

        abilityService.SetAbilityType(effectId, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(effectId, AbilityTypeModifier.Character);
        abilityService.SetLocation(effectId, Location.BattleArea);
        abilityService.SetActivation(effectId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(
            effectId,
            async (_, _, _, _, _, _, _) => await operation());

        abilityService.RegisterAbility(effectId, handler);
        return effectId;
    }
}
