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
using Models;
using NSubstitute;

/// <summary>
/// End-to-end scenarios for custom trigger events: an integer at or above the custom start that a Lua script passes in,
/// and that the engine treats as one opaque event. A trigger event is a plain id, not a set of flags.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-12):
/// <list type="bullet">
/// <item><description>Any int at or above <c>CustomStart</c> is a custom event. The engine never interprets its bits.</description></item>
/// <item><description>Agreed 2026-11-19: events are ids, not flags. An ability has exactly one event, so a combination of built-in events
/// (for example <c>Played | Digivolved</c>) is rejected when the ability is registered. A script registers the ability once per event.</description></item>
/// <item><description>Looking up a custom event that no ability uses returns nothing and does not throw.</description></item>
/// <item><description>A custom event is a trigger, not an interrupt. A card can raise it aimed at a specific card or character, and an
/// ability only triggers if its handler is among the targets, or if it has the Field modifier. This is the existing rule.</description></item>
/// </list>
/// These tests are written before the engine change (the swap from flags to ids) and are expected to fail until it is made.
/// <c>CustomStart</c> is <c>TriggerEvent.Custom</c>, which is <c>1 &lt;&lt; 24</c>.
/// </remarks>
public sealed class CustomEventsShould
{
    private const uint CustomStart = (uint) TriggerEvent.Custom;

    private static readonly TriggerEvent CustomA = (TriggerEvent)(CustomStart + 1);
    private static readonly TriggerEvent CustomB = (TriggerEvent)(CustomStart + 2);

    [Theory]
    [InlineData(AbilityType.Triggered)]
    [InlineData(AbilityType.Immediate)]
    [InlineData(AbilityType.EventHook)]
    public void RegisterAnAbilityUnderItsCustomEvent(AbilityType type)
    {
        // Requirement: a registered ability can be found by its custom event, for every ability type that is looked up by event.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));
        var abilityId = Register(setup, cardId, type, CustomA, AbilityTypeModifier.Character, () => { });

        var found = Lookup(setup, type, CustomA);

        Assert.Contains(abilityId, found.Select(a => a.AbilityIdentifier));
    }

    [Fact]
    public void NotLeakACustomEventIntoTheBuiltInEventsWhoseBitsItContains()
    {
        // Requirement: a custom id is never read as flags. CustomStart + 5 has the Played and Deleted bits (1 | 4) set as well, but it is
        // one custom event and must not appear under either built-in event.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));
        var customWithLowBits = (TriggerEvent)(CustomStart + 5);
        var abilityId = Register(setup, cardId, AbilityType.Triggered, customWithLowBits, AbilityTypeModifier.Character, () => { });

        var repository = setup.GetRequiredService<IAbilityRepository>();

        Assert.Contains(abilityId, repository.GetTriggeredAbilitiesByEvent(customWithLowBits).Select(a => a.AbilityIdentifier));
        Assert.DoesNotContain(abilityId, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played).Select(a => a.AbilityIdentifier));
        Assert.DoesNotContain(abilityId, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Deleted).Select(a => a.AbilityIdentifier));
    }

    [Theory]
    [InlineData(AbilityType.Triggered)]
    [InlineData(AbilityType.Immediate)]
    [InlineData(AbilityType.EventHook)]
    public void RejectACombinationOfBuiltInEventsWhenTheAbilityIsRegistered(AbilityType type)
    {
        // Requirement (2026-11-19): events are ids, so Played | Digivolved is not an event. Registering it fails loudly, for every ability type
        // that is looked up by event, instead of the ability silently never triggering.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));
        var combined = (TriggerEvent)((uint)TriggerEvent.Played | (uint)TriggerEvent.Digivolved);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            Register(setup, cardId, type, combined, AbilityTypeModifier.Character, () => { });
        });
    }

    [Fact]
    public void RejectAValueJustBelowTheCustomRangeWhenTheAbilityIsRegistered()
    {
        // Requirement: the custom range starts exactly at CustomStart. The value below it is not a built-in event either.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            Register(setup, cardId, AbilityType.Triggered, (TriggerEvent)(CustomStart - 1), AbilityTypeModifier.Character, () => { });
        });
    }

    [Fact]
    public void KeepRegisteringABuiltInEventAsBefore()
    {
        // Requirement (control): the swap from flags to ids must not change a single built-in event.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));
        var abilityId = Register(setup, cardId, AbilityType.Triggered, TriggerEvent.Digivolved, AbilityTypeModifier.Character, () => { });

        var repository = setup.GetRequiredService<IAbilityRepository>();

        Assert.Contains(abilityId, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Digivolved).Select(a => a.AbilityIdentifier));
        Assert.DoesNotContain(abilityId, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played).Select(a => a.AbilityIdentifier));
    }

    [Fact]
    public void ReturnNothingForACustomEventNoAbilityUses()
    {
        // Requirement: looking up an unused custom event is not an error. It returns an empty result for every lookup.
        var setup = NewDuel();
        var repository = setup.GetRequiredService<IAbilityRepository>();

        Assert.Empty(repository.GetTriggeredAbilitiesByEvent(CustomB));
        Assert.Empty(repository.GetImmediateAbilitiesByEvent(CustomB));
        Assert.Empty(repository.GetEventHooksByEvent(CustomB));
    }

    [Fact]
    public async Task TriggerAnAbilityWhenItsCustomEventIsRaisedAtItsCharacter()
    {
        // Requirement: raising a custom event aimed at a character triggers an ability on that character's card.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var runs = 0;
        Register(setup, cardId, AbilityType.Triggered, CustomA, AbilityTypeModifier.Character, () => runs++);

        await RaiseAndResolve(setup, CustomA, player, characterId);

        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task NotTriggerAnAbilityForADifferentCustomEvent()
    {
        // Requirement: two different custom events never cross.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var runs = 0;
        Register(setup, cardId, AbilityType.Triggered, CustomA, AbilityTypeModifier.Character, () => runs++);

        await RaiseAndResolve(setup, CustomB, player, characterId);
        Assert.Equal(0, runs);

        await RaiseAndResolve(setup, CustomA, player, characterId);
        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task TriggerOnlyTheCharacterTheEventWasAimedAt()
    {
        // Requirement: "trigger this event only for this card specifically". Two characters have an ability on the same custom
        // event, the event targets the first, and only the first one's ability runs.
        var setup = NewDuel();
        var player = new Player(0);
        var (firstCard, firstCharacter) = AddDigimon(setup, player, "CE-FIRST");
        var (secondCard, _) = AddDigimon(setup, player, "CE-SECOND");
        var firstRuns = 0;
        var secondRuns = 0;
        Register(setup, firstCard, AbilityType.Triggered, CustomA, AbilityTypeModifier.Character, () => firstRuns++);
        Register(setup, secondCard, AbilityType.Triggered, CustomA, AbilityTypeModifier.Character, () => secondRuns++);

        await RaiseAndResolve(setup, CustomA, player, firstCharacter);

        Assert.Equal(1, firstRuns);
        Assert.Equal(0, secondRuns);
    }

    [Fact]
    public async Task TriggerAFieldAbilityWhoseHandlerWasNotTargeted()
    {
        // Requirement: an ability with the Field modifier triggers for the event whatever it targets. This is the existing rule,
        // and it must also hold for custom events.
        var setup = NewDuel();
        var player = new Player(0);
        var (watcherCard, _) = AddDigimon(setup, player, "CE-WATCHER");
        var (_, targetedCharacter) = AddDigimon(setup, player, "CE-TARGET");
        var runs = 0;
        Register(setup, watcherCard, AbilityType.Triggered, CustomA, AbilityTypeModifier.Character | AbilityTypeModifier.Field, () => runs++);

        await RaiseAndResolve(setup, CustomA, player, targetedCharacter);

        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task RunAnEventHookForACustomEvent()
    {
        // Requirement: event hooks are looked up by event like triggers. A hook on a custom event runs when it is raised.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player);
        var runs = 0;
        Register(setup, cardId, AbilityType.EventHook, CustomA, AbilityTypeModifier.Character, () => runs++);

        // Hooks run when the event is added to the cluster, so no handler pass is needed.
        await setup.GetRequiredService<ITriggeredAbilityStackService>()
            .AddTriggeredAbilitiesToCluster(EventFor(CustomA, player, characterId));

        Assert.Equal(1, runs);
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(new Player(0), 10);

        // If more than one ability is offered at once, take the first. Single-ability tests never reach this.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(
        PuzzleHandlerMockCreation setup, Player player, string setId = "CE-DIGIMON")
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = setId, CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    private static AbilityId Register(
        PuzzleHandlerMockCreation setup,
        GameCardId cardId,
        AbilityType type,
        TriggerEvent trigger,
        AbilityTypeModifier modifier,
        Action onRun)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, type);
        abilityService.SetAbilityTypeModifier(abilityId, modifier);
        abilityService.SetEvent(abilityId, trigger);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            onRun();
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, cardId);
        return abilityId;
    }

    private static IEnumerable<RegisteredAbility> Lookup(PuzzleHandlerMockCreation setup, AbilityType type, TriggerEvent trigger)
    {
        var repository = setup.GetRequiredService<IAbilityRepository>();
        return type switch
        {
            AbilityType.Triggered => repository.GetTriggeredAbilitiesByEvent(trigger),
            AbilityType.Immediate => repository.GetImmediateAbilitiesByEvent(trigger),
            AbilityType.EventHook => repository.GetEventHooksByEvent(trigger),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };
    }

    private static EventProperties EventFor(TriggerEvent trigger, Player player, GameCharacterId target) => new()
    {
        TriggerEvent = trigger,
        EventReason = Reason.Effect,
        ReasonPlayer = player,
        TargetCharacters = [target],
    };

    private static async Task RaiseAndResolve(
        PuzzleHandlerMockCreation setup, TriggerEvent trigger, Player player, GameCharacterId target)
    {
        var stack = setup.GetRequiredService<ITriggeredAbilityStackService>();
        await stack.AddTriggeredAbilitiesToCluster(EventFor(trigger, player, target));
        stack.AddTriggerClusterToAbilityStack();
        await setup.PuzzleHandler.HandleAsync();
    }
}