namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;
using NSubstitute;

/// <summary>
/// Firing and lifecycle rules for custom trigger events that <see cref="CustomEventsShould"/> does not cover.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-13):
/// <list type="bullet">
/// <item><description>A custom-event ability whose condition is false does not trigger.</description></item>
/// <item><description>Two abilities on one card with the same custom event both trigger.</description></item>
/// <item><description>An unregistered ability stops triggering, and can be found by id and by handler while it is registered.</description></item>
/// <item><description>A player-handled ability does not trigger unless it has the Field modifier (existing rule for built-in events).</description></item>
/// </list>
/// ASSUMED (not verified): the same harness API as <see cref="CustomEventsShould"/>, plus
/// <c>IAbilityRepository.GetRegisteredAbilityById</c>, <c>IAbilityRepository.GetAbilitiesRegisteredToOriginalHandler</c> and
/// <c>IAbilityService.UnregisterAbility</c> being reachable from the test project.
/// Not covered here: Immediate abilities firing through the InterruptiveHandler, and handler-not-in-location, because I could not verify
/// how the default location is set on a test ability. Say if you want those added.
/// </remarks>
public sealed class CustomEventFiringShould
{
    private static readonly TriggerEvent CustomA = (TriggerEvent)((uint)TriggerEvent.Custom + 1);

    [Fact]
    public async Task NotTriggerWhenTheConditionIsFalse()
    {
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var runs = 0;
        Register(setup, cardId, CustomA, AbilityTypeModifier.Character, condition: false, () => runs++);

        await RaiseAndResolve(setup, player, characterId);

        Assert.Equal(0, runs);
    }

    [Fact]
    public async Task TriggerEveryAbilityOnTheSameCardForTheSameCustomEvent()
    {
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var runs = 0;
        Register(setup, cardId, CustomA, AbilityTypeModifier.Character, condition: true, () => runs++);
        Register(setup, cardId, CustomA, AbilityTypeModifier.Character, condition: true, () => runs++);

        await RaiseAndResolve(setup, player, characterId);

        Assert.Equal(2, runs);
    }

    [Fact]
    public async Task StopTriggeringOnceTheAbilityIsUnregistered()
    {
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var runs = 0;
        var abilityId = Register(setup, cardId, CustomA, AbilityTypeModifier.Character, condition: true, () => runs++);

        await RaiseAndResolve(setup, player, characterId);
        Assert.Equal(1, runs);

        Assert.True(setup.GetRequiredService<IAbilityRepository>().UnregisterAbility(abilityId));
        await RaiseAndResolve(setup, player, characterId);

        Assert.Equal(1, runs);
    }

    [Fact]
    public void FindACustomAbilityByIdAndByItsHandlerWhileRegistered()
    {
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));
        var abilityId = Register(setup, cardId, CustomA, AbilityTypeModifier.Character, condition: true, () => { });
        var repository = setup.GetRequiredService<IAbilityRepository>();

        var byId = repository.GetRegisteredAbilityById(abilityId);

        Assert.NotNull(byId);
        Assert.Contains(abilityId, repository.GetAbilitiesRegisteredToOriginalHandler(byId.Handler).Select(a => a.AbilityIdentifier));
    }

    [Fact]
    public async Task NotTriggerAPlayerHandledAbilityWithoutTheFieldModifier()
    {
        // A player handler is never "targeted" (IsFieldOrSatisfySingle returns false for it), so only Field makes it fire.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var withoutField = 0;
        var withField = 0;
        RegisterForPlayer(setup, cardId, player, AbilityTypeModifier.Player, () => withoutField++);
        RegisterForPlayer(setup, cardId, player, AbilityTypeModifier.Player | AbilityTypeModifier.Field, () => withField++);

        await RaiseAndResolve(setup, player, characterId);

        Assert.Equal(0, withoutField);
        Assert.Equal(1, withField);
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(new Player(0), 10);
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(PuzzleHandlerMockCreation setup, Player player)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = "CF-DIGIMON", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 0, Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    private static AbilityId Register(
        PuzzleHandlerMockCreation setup, GameCardId cardId, TriggerEvent trigger, AbilityTypeModifier modifier, bool condition, Action onRun)
    {
        var abilityService = Build(setup, cardId, trigger, modifier, condition, onRun, out var abilityId);
        abilityService.RegisterAbility(abilityId, cardId);
        return abilityId;
    }

    private static void RegisterForPlayer(
        PuzzleHandlerMockCreation setup, GameCardId cardId, Player player, AbilityTypeModifier modifier, Action onRun)
    {
        var abilityService = Build(setup, cardId, CustomA, modifier, true, onRun, out var abilityId);
        abilityService.RegisterAbility(abilityId, player);
    }

    private static IAbilityService Build(
        PuzzleHandlerMockCreation setup, GameCardId cardId, TriggerEvent trigger, AbilityTypeModifier modifier, bool condition, Action onRun,
        out AbilityId abilityId)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, modifier);
        abilityService.SetEvent(abilityId, trigger);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => condition);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            onRun();
            return Task.FromResult(0);
        });
        return abilityService;
    }

    private static async Task RaiseAndResolve(PuzzleHandlerMockCreation setup, Player player, GameCharacterId target)
    {
        var stack = setup.GetRequiredService<ITriggeredAbilityStackService>();
        await stack.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [CustomA],
            EventReason = Reason.Effect,
            ReasonPlayer = player,
            TargetCharacters = [target],
        });
        stack.AddTriggerClusterToAbilityStack();

        // PuzzleHandler.HandleAsync activates ONE pending triggered ability per call, so keep going until none are left.
        // Stop there rather than call it once more, as the next pass would ask the turn player for a main phase action.
        var guard = 0;
        while (stack.GetTriggeredAbilitiesToActivate().Abilities.Any())
        {
            Assert.True(++guard < 20, "Triggered abilities did not drain.");
            await setup.PuzzleHandler.HandleAsync();
        }
    }
}