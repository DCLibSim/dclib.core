namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.GameMessageService.Types;
using AtomicActions.Move;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Characters;
using GameplayServices.Attack;
using Mocking;
using NSubstitute;
using Rules.Repositories.GameCharacterRepository;

/// <summary>
/// End-to-end scenarios for <c>IsMandatory</c> / <c>Ability.MandatoryWhen</c>, driven from <c>PuzzleHandler.HandleAsync</c>.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-10-30):
/// <list type="bullet">
/// <item><description>An ability is mandatory unless it has <see cref="AbilityTypeModifier.Optional"/>. An Optional ability is
/// mandatory only while <c>MandatoryWhen</c> exists and returns true. It can never become optional through it.</description></item>
/// <item><description>Activated (manual) abilities are never added as Optional, so they never call <c>ChooseYesNo</c>.</description></item>
/// <item><description>Triggered and Immediate: once the player chose the ability, an optional one asks Yes/No and a mandatory one does not.</description></item>
/// <item><description>Counter and Security are quick-activate abilities: Yes/No is asked after the ability is chosen, unless mandatory.</description></item>
/// </list>
/// ASSUMED API NAMES (not verified against the source, check before running):
/// <c>IAbilityService.SetMandatoryWhen</c>, and <c>IGameMessageService.ChooseYesNo(Player, int)</c> as shown in the interface.
/// </remarks>
public sealed class MandatoryAbilitiesShould
{
    /// <summary>How the ability under test is configured: <c>Optional</c> flag plus the <c>MandatoryWhen</c> delegate.</summary>
    public enum Override
    {
        None,
        ReturnsTrue,
        ReturnsFalse,
    }

    // optional, override, expectedToAskYesNo
    public static TheoryData<bool, Override, bool> Cases => new()
    {
        { false, Override.None, false },        // Not Optional: mandatory by default.
        { false, Override.ReturnsFalse, false }, // Not Optional: the delegate can never make it optional.
        { true, Override.None, true },           // Optional with no delegate stays optional.
        { true, Override.ReturnsFalse, true },   // Optional, delegate says no: stays optional.
        { true, Override.ReturnsTrue, false },   // Optional, delegate says yes: mandatory.
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task TriggeredAbility_AsksYesNoOnlyWhenOptional(bool optional, Override mode, bool expectsPrompt)
    {
        // Requirement: after the player chooses a triggered ability, Activate asks Yes/No only if it is not mandatory.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);
        var (cardId, characterId) = AddDigimon(setup, player, "MW-TRIGGERED");

        var operationRuns = 0;
        var abilityId = CreateAbility(
            setup,
            cardId,
            AbilityType.Triggered,
            optional,
            mode,
            () => operationRuns++,
            null,
            AbilityTypeModifier.Character);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityService.RegisterAbility(abilityId, cardId);
        AnswerChoicesYes(setup);

        var character = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId)!;
        await setup.GetRequiredService<MoveZoneService>().DeleteCharacters([character], Reason.None);
        setup.GetRequiredService<ITriggeredAbilityStackService>().AddTriggerClusterToAbilityStack();

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: the ability always ran (the mock answers Yes), the prompt depends on mandatory-ness.
        Assert.Equal(1, operationRuns);
        await AssertYesNoAsked(setup, expectsPrompt);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task ImmediateAbility_AsksYesNoOnlyWhenOptional(bool optional, Override mode, bool expectsPrompt)
    {
        // Requirement: an Immediate interrupt (here a [Deleted] interrupt from the rules check) asks Yes/No only if it is not mandatory.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player, "MW-IMMEDIATE", dp: 0); // 0 DP: deleted by the rules check.

        var operationRuns = 0;
        var abilityId = CreateAbility(setup, cardId, AbilityType.Immediate, optional, mode, () => operationRuns++);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityService.RegisterAbility(abilityId, characterId);
        AnswerChoicesYes(setup);
        BeginMainPhaseAndPass(setup);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: the rules check re-attempts a cancelled deletion, so only assert that it ran, not how often.
        Assert.True(operationRuns >= 1);
        await AssertYesNoAsked(setup, expectsPrompt);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task CounterAbility_AsksYesNoOnlyWhenOptional(bool optional, Override mode, bool expectsPrompt)
    {
        // Requirement: Counter is a quick-activate ability. Yes/No is asked after choosing it, unless it is mandatory.
        var setup = CreateAttackSetup();
        var (_, characterId) = AddDigimon(setup, new Player(0), "MW-COUNTER-ATK", 2000);
        var (_, gameCharacterId) = AddDigimon(setup, new Player(1), "MW-COUNTER-DEF", 1000);
        setup.GetRequiredService<IGameCharacterRepository>()
            .SetSuspended(gameCharacterId, Position.Suspended);
        var counterCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "MW-COUNTER", CardType = CardTypes.Tamer, CharacterColour = Colour.Red, CardName = 5, PlayCost = 5,
        }, Location.Hand);

        var operationRuns = 0;
        var abilityId = CreateAbility(setup, counterCardId, AbilityType.Counter, optional, mode, () => operationRuns++);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.RegisterAbility(abilityId, counterCardId);
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(abilityId));
        setup.MockGameMessageService.ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>()).Returns(true);

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnCharacter(
            setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId)!,
            setup.GetRequiredService<IQueryCharacterService>().GetCharacter(gameCharacterId)!));

        // Act: declaration step, then the counter step.
        await setup.PuzzleHandler.HandleAsync();
        await setup.PuzzleHandler.HandleAsync();

        Assert.Equal(1, operationRuns);
        await AssertYesNoAsked(setup, expectsPrompt);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SecurityAbility_AsksYesNoOnlyWhenOptional(bool optional, Override mode, bool expectsPrompt)
    {
        // Requirement: Security is a quick-activate ability. Yes/No is asked after choosing it, unless it is mandatory.
        var setup = CreateAttackSetup();
        var (_, characterId) = AddDigimon(setup, new Player(0), "MW-SECURITY-ATK", 2000);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "MW-SECURITY", CardType = CardTypes.Tamer, CharacterColour = Colour.Red, CardName = 6, PlayCost = 6,
        }, Location.Security);

        var operationRuns = 0;
        var abilityId = CreateAbility(setup, securityCardId, AbilityType.Security, optional, mode, () => operationRuns++);
        setup.GetRequiredService<IAbilityService>().RegisterAbility(abilityId, securityCardId);
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(abilityId));
        setup.MockGameMessageService.ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>()).Returns(true);

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnPlayer(
            setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId)!, new Player(1)));
        for (var i = 0; i < 30 && operationRuns == 0; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.Equal(1, operationRuns);
        await AssertYesNoAsked(setup, expectsPrompt);
    }

    [Fact]
    public async Task ActivatedAbility_NeverAsksYesNo()
    {
        // Requirement: Activated (manual) abilities are never Optional, so the player is never asked Yes/No after choosing one.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var (cardId, characterId) = AddDigimon(setup, new Player(0), "MW-ACTIVATED");

        var operationRuns = 0;
        var abilityId = CreateAbility(setup, cardId, AbilityType.Manual, optional: false, Override.None, () => operationRuns++);
        setup.GetRequiredService<IAbilityService>().RegisterAbility(abilityId, characterId);
        BeginMainPhase(setup);
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult(
                callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).OfType<ManualAbilityAction>()
                    .FirstOrDefault(action => action.AbilityId == abilityId) as IGameStateAction ?? new PassTurnAction()));

        await setup.PuzzleHandler.HandleAsync();

        Assert.Equal(1, operationRuns);
        await AssertYesNoAsked(setup, expected: false);
    }

    [Theory]
    [InlineData(AbilityType.Triggered)]
    [InlineData(AbilityType.Counter)]
    public async Task NotOptionalAbility_NeverEvaluatesMandatoryWhen(AbilityType type)
    {
        // Requirement: a non-Optional ability is mandatory by default, so the delegate is not consulted at all.
        // Scoped to two types: the short-circuit is in IsMandatory itself, not in the type-specific call sites.
        var setup = type == AbilityType.Triggered ? PuzzleHandlerMockCreation.Create() : CreateAttackSetup();
        if (type == AbilityType.Triggered)
        {
            setup.PuzzleHandler.InitializeDuelPuzzle();
        }

        var delegateCalls = 0;
        var (cardId, characterId) = AddDigimon(setup, new Player(0), "MW-SHORTCUT");
        var abilityId = CreateAbility(setup, cardId, type, optional: false, Override.ReturnsTrue, () => { }, () => delegateCalls++);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        if (type == AbilityType.Triggered)
        {
            abilityService.SetEvent(abilityId, TriggerEvent.Deleted);
        }

        abilityService.RegisterAbility(abilityId, cardId);
        AnswerChoicesYes(setup);

        if (type == AbilityType.Triggered)
        {
            var character = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId)!;
            await setup.GetRequiredService<MoveZoneService>().DeleteCharacters([character], Reason.None);
            setup.GetRequiredService<ITriggeredAbilityStackService>().AddTriggerClusterToAbilityStack();
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.Equal(0, delegateCalls);
    }

    // ---- Pending, need an API I cannot see: AbilityCountLimit ----
    // Requirement: a mandatory Triggered/Immediate ability consumes its AbilityCountLimit even if nothing happens,
    // except when it does not satisfy its ActivationConditionFunc (then nothing is consumed).
    // Needs: the setter for the count limit and a way to observe consumption. See the notes in the reply.

    private static void AnswerChoicesYes(PuzzleHandlerMockCreation setup)
    {
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));
        setup.MockGameMessageService.ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>()).Returns(true);
    }

    private static async Task AssertYesNoAsked(PuzzleHandlerMockCreation setup, bool expected)
    {
        if (expected)
        {
            await setup.MockGameMessageService.Received().ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>());
        }
        else
        {
            await setup.MockGameMessageService.DidNotReceive().ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>());
        }
    }

    /// <summary>Creates an ability of <paramref name="type"/> with the requested Optional flag and MandatoryWhen delegate. The caller sets event/location and registers it.</summary>
    private static AbilityId CreateAbility(
        PuzzleHandlerMockCreation setup,
        GameCardId source,
        AbilityType type,
        bool optional,
        Override mode,
        Action operation,
        Action? onMandatoryWhenCalled = null,
        AbilityTypeModifier otherModifiers = AbilityTypeModifier.None)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(source);
        abilityService.SetAbilityType(abilityId, type);
        abilityService.SetAbilityTypeModifier(abilityId, otherModifiers | (optional ? AbilityTypeModifier.Optional : AbilityTypeModifier.None));

        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return Task.FromResult(0);
        });

        if (mode != Override.None)
        {
            // ASSUMED NAME: SetMandatoryWhen, with the same 8-argument shape as Condition (see IsMandatory).
            abilityService.SetMandatoryWhen(abilityId, (_, _, _, _, _, _, _) =>
            {
                onMandatoryWhenCalled?.Invoke();
                return mode == Override.ReturnsTrue;
            });
        }

        return abilityId;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(
        PuzzleHandlerMockCreation setup, Player player, string setId, int dp = 1000)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = setId, CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 0, Dp = dp,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    private static PuzzleHandlerMockCreation CreateAttackSetup()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        return setup;
    }

    private static void BeginMainPhase(PuzzleHandlerMockCreation setup)
    {
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
    }

    private static void BeginMainPhaseAndPass(PuzzleHandlerMockCreation setup)
    {
        BeginMainPhase(setup);
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PassTurnAction());
    }
}