namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AtomicActions.Move;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using Mocking;

/// <summary>
/// There are two different things that can put a character's top card under another character, and from a card's point
/// of view they look the same:
/// <list type="bullet">
/// <item><b>Moving a card</b>: one card leaves a character's stack. The old character keeps the rest of its stack, and
/// refuses if that card is the only one it has.</item>
/// <item><b>Placing a character</b>: the whole character (top card, digivolution cards and links) goes under another
/// character, and the old character stops existing. A character with only a top card is allowed.</item>
/// </list>
/// These tests pin down that difference with the calls that exist today (<c>AddCardToCharacterBottomDigivolutionCard</c>
/// for a card, <c>MergeCharacters</c> for a character), before it is decided how a Playing character expresses it.
/// </summary>
public class PlacingCharactersUnderCharactersShould
{
    private static readonly Player Player0 = new(0);

    // ---------------------------------------------------------------- the same lone card, two different intents

    [Fact]
    public async Task AllowPlacingACharacterWithOnlyATopCardUnderAnotherCharacter()
    {
        // Requirement: placing a whole character is not refused just because it only has one card.
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTopCard = placed.TopCard;

        var merged = await Merge(setup, into, placed);

        Assert.True(merged);
        Assert.Single(into.DigivolutionCards, placedTopCard);
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
    }

    [Fact]
    public void RefuseMovingTheOnlyCardOfACharacterUnderAnotherCharacter()
    {
        // Requirement: the same lone top card, moved as a single card, is refused and the old character is untouched.
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var from = CreateFieldCharacter(setup, digivolutionCards: 0);

        var moved = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, from.TopCard), into);

        Assert.False(moved);
        Assert.Empty(into.DigivolutionCards);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(from.CharacterIdentifier));
    }

    // ---------------------------------------------------------------- placing a whole character

    [Fact]
    public async Task MoveTheWholeStackAndLinksWhenPlacingACharacter()
    {
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 1);
        var placed = CreateFieldCharacter(setup, digivolutionCards: 2);
        var placedTop = placed.TopCard;
        var placedUnder = placed.DigivolutionCards.ToArray();
        var linkId = setup.PuzzleHandler.AddCardToCharacter(NewCard(), placed.CharacterIdentifier, Location.LinkedCard);
        var intoUnder = into.DigivolutionCards.ToArray();

        var merged = await Merge(setup, into, placed);

        Assert.True(merged);
        // Requirement: the character's own cards stay first, then the placed character's top card, then its stack.
        Assert.Equal(intoUnder.Concat([placedTop]).Concat(placedUnder), into.DigivolutionCards);
        Assert.Contains(linkId, into.LinkedCards);
        Assert.DoesNotContain(placed.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
    }

    [Fact]
    public async Task LeaveTheTopCardOfTheCharacterItWasPlacedUnderOnTop()
    {
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var intoTop = into.TopCard;
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);

        await Merge(setup, into, placed);

        Assert.Equal(intoTop, into.TopCard);
    }

    // ---------------------------------------------------------------- moving a single card out of a stack

    [Fact]
    public void LeaveTheNextCardOnTopWhenOnlyTheTopCardIsMovedOutOfAStack()
    {
        // Requirement: moving just the top card of a character with a stack is allowed, the old character stays on the
        // field, and its next card becomes the top card.
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var from = CreateFieldCharacter(setup, digivolutionCards: 2);
        var movedTop = from.TopCard;
        var nextCard = from.DigivolutionCards[0];
        var lastCard = from.DigivolutionCards[1];

        var moved = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, movedTop), into);

        Assert.True(moved);
        Assert.Single(into.DigivolutionCards, movedTop);
        Assert.Equal(nextCard, from.TopCard);
        Assert.Equal(new[] { lastCard }, from.DigivolutionCards);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(from.CharacterIdentifier));
    }

    [Fact]
    public void KeepTheRestOfTheStackWhenASingleDigivolutionCardIsMovedOut()
    {
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var from = CreateFieldCharacter(setup, digivolutionCards: 2);
        var topCard = from.TopCard;
        var movedCard = from.DigivolutionCards[0];
        var keptCard = from.DigivolutionCards[1];

        setup.GetRequiredService<MoveZoneService>().AddCardToCharacterBottomDigivolutionCard(Get(setup, movedCard), into);

        Assert.Equal(topCard, from.TopCard);
        Assert.Equal(new[] { keptCard }, from.DigivolutionCards);
        Assert.Single(into.DigivolutionCards, movedCard);
    }

    // ---------------------------------------------------------------- placing characters when one of them is still Playing
    // These use the call that exists today. How a Playing character should say "place the whole character" is not decided,
    // so each one states the proposed behaviour.

    [Fact(Skip = "Needs a decision. Proposed: placing a field character under a Playing one is deferred, so the field character stays on the field until the Playing character enters, then goes under it and is removed.")]
    public async Task KeepAFieldCharacterOnTheFieldUntilThePlayingCharacterItWasPlacedUnderEnters()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var fieldTop = field.TopCard;
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        var merged = await Merge(setup, playing, field);

        Assert.True(merged);
        Assert.Contains(field.CharacterIdentifier, fieldRepository.GetCharactersInBattleArea(Player0));

        setup.GetRequiredService<MoveZoneService>().MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Single(playing.DigivolutionCards, fieldTop);
        Assert.DoesNotContain(field.CharacterIdentifier, fieldRepository.GetCharactersInBattleArea(Player0));
    }

    [Fact(Skip = "Needs a decision. Proposed: placing a Playing character under a field character discards the Playing character, and its cards go under the field character.")]
    public async Task DiscardAPlayingCharacterThatIsPlacedUnderAFieldCharacter()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var playingCardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, playingCardId);

        var merged = await Merge(setup, field, playing);

        Assert.True(merged);
        Assert.Single(field.DigivolutionCards, playingCardId);
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(playing.CharacterIdentifier));
    }

    [Fact(Skip = "Needs a decision. Proposed: placing a Playing character under another Playing character discards the inner one, and the outer one enters the field with its cards under it, without error.")]
    public async Task DiscardAPlayingCharacterThatIsPlacedUnderAnotherPlayingCharacter()
    {
        var setup = Create();
        var outerCardId = AddCard(setup, Location.Hand);
        var innerCardId = AddCard(setup, Location.Hand);
        var outer = CreatePlayingCharacter(setup, outerCardId);
        var inner = CreatePlayingCharacter(setup, innerCardId);

        var merged = await Merge(setup, outer, inner);
        setup.GetRequiredService<MoveZoneService>().MoveCharacterBetweenField(outer, Location.BattleArea);

        Assert.True(merged);
        Assert.Single(outer.DigivolutionCards, innerCardId);
        Assert.Equal(Location.Unknown, setup.GetRequiredService<IGameFieldRepository>().GetCharacterLocation(inner.CharacterIdentifier));
    }

    [Fact(Skip = "Needs a decision. Proposed: if the Playing character it was placed under is discarded, the field character is left completely untouched.")]
    public async Task LeaveAFieldCharacterUntouchedWhenThePlayingCharacterItWasPlacedUnderIsDiscarded()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var fieldTop = field.TopCard;
        var fieldUnder = field.DigivolutionCards.ToArray();
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        await Merge(setup, playing, field);
        setup.GetRequiredService<MoveZoneService>().DiscardPlayingCharacters([playing]);

        Assert.Equal(fieldTop, field.TopCard);
        Assert.Equal(fieldUnder, field.DigivolutionCards);
        Assert.Contains(field.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
    }

    // ---------------------------------------------------------------- helpers

    private static Task<bool> Merge(PuzzleHandlerMockCreation setup, GameCharacter into, GameCharacter other) =>
        setup.GetRequiredService<MoveZoneService>().MergeCharacters(into, other);

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static Card NewCard(CardTypes cardType = CardTypes.Digimon) => new()
    {
        SetId = "TEST-001",
        CardType = cardType,
        Colour = Colour.Red,
        CardName = 1,
        PlayCost = 3,
        DP = 1000,
    };

    private static GameCardId AddCard(PuzzleHandlerMockCreation setup, Location location) =>
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), location);

    private static GameCard Get(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;

    private static GameCharacter CreateFieldCharacter(PuzzleHandlerMockCreation setup, int digivolutionCards)
    {
        var topCardId = AddCard(setup, Location.BattleArea | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(Player0, topCardId, Location.BattleArea);
        for (var i = 0; i < digivolutionCards; i++)
        {
            setup.PuzzleHandler.AddCardToCharacter(NewCard(), characterId, Location.DigivolutionCard);
        }

        return setup.GetRequiredService<IGameCharacterRepository>().Get(characterId)!;
    }

    private static GameCharacter CreatePlayingCharacter(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<MoveZoneService>().CreateCharacter(Get(setup, cardId), Player0, Location.Playing);
}
