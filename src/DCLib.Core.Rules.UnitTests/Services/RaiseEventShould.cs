namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;
using NSubstitute;

/// <summary>
/// <see cref="IGameStateService.RaiseEvent"/>: the public way for a script to raise a custom trigger event.
/// </summary>
/// <remarks>
/// Developer requirements:
/// <list type="bullet">
/// <item><description>Agreed 2026-11-19: only a custom event (at or above <see cref="TriggerEvent.Custom"/>) can be raised. A built-in event
/// (or None) is raised by the engine itself, so a script cannot fake one. The call is rejected with an <see cref="ArgumentOutOfRangeException"/>.</description></item>
/// <item><description>Agreed 2026-11-13 ("trigger this event only for this card specifically"): an event aimed at a card reaches the abilities that
/// card's character handles (those with the Character modifier), and no other card's. Without this a card-targeted event never reaches a
/// Character-modifier ability, because that ability's handler is the character, which is not a target.</description></item>
/// <item><description>A character target still works as before.</description></item>
/// </list>
/// These are written before the engine change and are expected to fail until it is made.
/// ASSUMED (not verified): that <see cref="IGameStateService"/> is resolvable from the test provider, as the other public services are, and that
/// a digimon placed with <c>AddCardToLocation</c> and <c>CreateCharacterOnField</c> is found by the engine from its card.
/// </remarks>
public sealed class RaiseEventShould
{
    private static readonly TriggerEvent CustomA = (TriggerEvent)((uint)TriggerEvent.Custom + 1);

    [Theory]
    [InlineData(TriggerEvent.None)]
    [InlineData(TriggerEvent.Played)]
    [InlineData(TriggerEvent.Deleted)]
    [InlineData(TriggerEvent.ToHand)]
    public async Task RejectARaisedEventThatIsNotCustom(TriggerEvent trigger)
    {
        // Requirement: scripts raise custom events only. The engine owns the built-in ones.
        var setup = NewDuel();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            setup.GetRequiredService<IGameStateService>().RaiseEvent(new EventProperties
            {
                TriggerEvent = trigger,
                EventReason = Reason.Effect,
            }));
    }

    [Fact]
    public async Task RejectARaisedEventJustBelowTheCustomRange()
    {
        // Requirement: the custom range starts exactly at TriggerEvent.Custom.
        var setup = NewDuel();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            setup.GetRequiredService<IGameStateService>().RaiseEvent(new EventProperties
            {
                TriggerEvent = (TriggerEvent)((uint)TriggerEvent.Custom - 1),
                EventReason = Reason.Effect,
            }));
    }

    [Fact]
    public async Task TriggerACharacterAbilityWhenTheEventIsAimedAtItsCard()
    {
        // Requirement: aimed at the card, the event reaches the ability its character handles.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, _) = AddDigimon(setup, player, "RE-TARGET");
        var runs = 0;
        Register(setup, cardId, CustomA, () => runs++);

        await RaiseAndResolve(setup, new EventProperties
        {
            TriggerEvent = CustomA,
            EventReason = Reason.Effect,
            ReasonPlayer = player,
            TargetCards = [cardId],
        });

        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task NotTriggerAnotherCardsAbilityWhenTheEventIsAimedAtOneCard()
    {
        // Requirement: "only this card specifically". Two cards have an ability on the same custom event and only the targeted card's runs.
        var setup = NewDuel();
        var player = new Player(0);
        var (targetCard, _) = AddDigimon(setup, player, "RE-TARGET");
        var (otherCard, _) = AddDigimon(setup, player, "RE-OTHER");
        var targetRuns = 0;
        var otherRuns = 0;
        Register(setup, targetCard, CustomA, () => targetRuns++);
        Register(setup, otherCard, CustomA, () => otherRuns++);

        await RaiseAndResolve(setup, new EventProperties
        {
            TriggerEvent = CustomA,
            EventReason = Reason.Effect,
            ReasonPlayer = player,
            TargetCards = [targetCard],
        });

        Assert.Equal(1, targetRuns);
        Assert.Equal(0, otherRuns);
    }

    [Fact]
    public async Task KeepTriggeringACharacterAbilityWhenTheEventIsAimedAtTheCharacter()
    {
        // Requirement (control): a character target is unchanged by the card handling.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, characterId) = AddDigimon(setup, player, "RE-TARGET");
        var runs = 0;
        Register(setup, cardId, CustomA, () => runs++);

        await RaiseAndResolve(setup, new EventProperties
        {
            TriggerEvent = CustomA,
            EventReason = Reason.Effect,
            ReasonPlayer = player,
            TargetCharacters = [characterId],
        });

        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task NotTriggerACharacterAbilityWhenTheEventHasNoTarget()
    {
        // Requirement (control): with no target, only Field abilities trigger. This ability has no Field modifier.
        var setup = NewDuel();
        var player = new Player(0);
        var (cardId, _) = AddDigimon(setup, player, "RE-TARGET");
        var runs = 0;
        Register(setup, cardId, CustomA, () => runs++);

        await RaiseAndResolve(setup, new EventProperties
        {
            TriggerEvent = CustomA,
            EventReason = Reason.Effect,
            ReasonPlayer = player,
        });

        Assert.Equal(0, runs);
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

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(PuzzleHandlerMockCreation setup, Player player, string setId)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = setId, CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    // A triggered ability on the card's character (Character modifier, no Field modifier) that counts how often it runs.
    private static void Register(PuzzleHandlerMockCreation setup, GameCardId cardId, TriggerEvent trigger, Action onRun)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
        abilityService.SetEvent(abilityId, trigger);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            onRun();
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, cardId);
    }

    private static async Task RaiseAndResolve(PuzzleHandlerMockCreation setup, EventProperties properties)
    {
        await setup.GetRequiredService<IGameStateService>().RaiseEvent(properties);
        setup.GetRequiredService<ITriggeredAbilityStackService>().AddTriggerClusterToAbilityStack();
        await setup.PuzzleHandler.HandleAsync();
    }
}
