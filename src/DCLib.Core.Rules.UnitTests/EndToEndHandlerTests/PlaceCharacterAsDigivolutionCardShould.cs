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
/// Developer requirement: moving a <b>character</b> is different from moving a <b>card</b>.
/// <list type="bullet">
/// <item>Moving a card moves only that card, and does nothing if it is the only card of a character
/// (<c>AddCardToCharacterBottomDigivolutionCard</c>).</item>
/// <item>Moving a character moves its top card and trashes its bottom cards, and the character stops existing
/// (<c>PlaceCharacterAsDigivolutionCard</c>). For example the Paladin Mode ACE material of a DigiXros.</item>
/// </list>
/// This is not the same as <c>MergeCharacters</c>, which keeps the whole stack.
/// </summary>
public class PlaceCharacterAsDigivolutionCardShould
{
    private static readonly Player Player0 = new(0);

    [Fact]
    public void MoveTheTopCardUnderTheOtherCharacterAndTrashTheBottomCards()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 2);
        var placedTop = placed.TopCard;
        var placedBottom = placed.DigivolutionCards.ToArray();
        var into = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var result = setup.GetRequiredService<MoveZoneService>().PlaceCharacterAsDigivolutionCard(placed, into);

        Assert.True(result);
        Assert.Single(into.DigivolutionCards, placedTop);
        Assert.True(CardLocation(setup, placedTop).HasFlag(Location.Playing | Location.DigivolutionCard));
        var trash = setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0).ToList();
        Assert.All(placedBottom, card => Assert.Contains(card, trash));
    }

    [Fact]
    public void RemoveThePlacedCharacterFromTheField()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 1);
        var into = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        setup.GetRequiredService<MoveZoneService>().PlaceCharacterAsDigivolutionCard(placed, into);

        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
        Assert.DoesNotContain(placed.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
    }

    [Fact]
    public void AllowACharacterThatOnlyHasATopCard()
    {
        // This is the case a card move refuses: the only card of a character. Moving the character is allowed.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTop = placed.TopCard;
        var into = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var result = setup.GetRequiredService<MoveZoneService>().PlaceCharacterAsDigivolutionCard(placed, into);

        Assert.True(result);
        Assert.Single(into.DigivolutionCards, placedTop);
        Assert.Empty(setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
    }

    [Fact]
    public void PlaceACharacterUnderACharacterThatIsAlreadyOnTheField()
    {
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placed = CreateFieldCharacter(setup, digivolutionCards: 1);
        var placedTop = placed.TopCard;
        var placedBottom = placed.DigivolutionCards[0];

        var result = setup.GetRequiredService<MoveZoneService>().PlaceCharacterAsDigivolutionCard(placed, into);

        Assert.True(result);
        Assert.Single(into.DigivolutionCards, placedTop);
        Assert.True(CardLocation(setup, placedTop).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.Contains(placedBottom, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact]
    public void PlaceAPlayingCharacterUnderAnotherPlayingCharacter()
    {
        // The top card of the placed character is still in hand, so it moves from there. The cards that were placed
        // under the placed character are its bottom cards, so they are trashed.
        var setup = Create();
        var placedCardId = AddCard(setup, Location.Hand);
        var materialId = AddCard(setup, Location.Hand);
        var placed = CreatePlayingCharacter(setup, placedCardId);
        var into = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialId), placed);

        var result = moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);

        Assert.True(result);
        Assert.Single(into.DigivolutionCards, placedCardId);
        Assert.True(CardLocation(setup, placedCardId).HasFlag(Location.Playing | Location.DigivolutionCard));
        Assert.Contains(materialId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
    }

    [Fact]
    public void TrashThePlacedTopCardToo_WhenThePlayThenFails()
    {
        // Rule 7-2-2-11: everything placed under the card being played is trashed when the play fails.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTop = placed.TopCard;
        var into = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);

        moveZoneService.DiscardPlayingCharacters([into]);

        Assert.Contains(placedTop, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact]
    public void RefuseToPlaceACharacterUnderItself()
    {
        var setup = Create();
        var character = CreateFieldCharacter(setup, digivolutionCards: 1);
        var top = character.TopCard;

        var result = setup.GetRequiredService<MoveZoneService>().PlaceCharacterAsDigivolutionCard(character, character);

        Assert.False(result);
        Assert.Equal(top, character.TopCard);
        Assert.Single(character.DigivolutionCards);
        Assert.Empty(setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact(Skip = "Needs a decision. Proposed: linked cards of a placed character are trashed with its bottom cards, as when a character leaves the field.")]
    public void TrashTheLinkedCardsOfThePlacedCharacter()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var linkId = setup.PuzzleHandler.AddCardToCharacter(NewCard(), placed.CharacterIdentifier, Location.LinkedCard);
        var into = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        setup.GetRequiredService<MoveZoneService>().PlaceCharacterAsDigivolutionCard(placed, into);

        Assert.Contains(linkId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    // ---------------------------------------------------------------- helpers

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static Card NewCard() => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
        Colour = Colour.Red,
        CardName = 1,
        PlayCost = 3,
        DP = 1000,
    };

    private static GameCardId AddCard(PuzzleHandlerMockCreation setup, Location location) =>
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), location);

    private static GameCard Get(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;

    private static Location CardLocation(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(cardId);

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
