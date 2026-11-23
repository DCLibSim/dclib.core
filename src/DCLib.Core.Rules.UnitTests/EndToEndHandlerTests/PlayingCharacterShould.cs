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
/// Developer requirement (rule 7-2-2-11 and the AncientTroymon / DigiXros example): while a card is being played, a
/// character for it exists in the Playing zone (<see cref="Location.Playing"/>).
/// <list type="bullet">
/// <item>The card being played stays where it is (in hand). Only the character is created.</item>
/// <item>Cards placed under the Playing character (DigiXros materials, Assembly, effects) really move at that moment,
/// into the Playing zone, so everything that reacts to a card leaving its zone can react.</item>
/// <item>Moving a card moves only that card. If it is the only card of a character, nothing happens.</item>
/// <item>If the play can no longer go ahead, the Playing character is removed, the card being played stays in hand
/// (without triggering anything), and every card placed under the character is trashed.</item>
/// <item>If the play goes ahead, the character and everything in its stack move onto the field.</item>
/// </list>
/// </summary>
public class PlayingCharacterShould
{
    private static readonly Player Player0 = new(0);

    // ---------------------------------------------------------------- creating the Playing character

    [Fact]
    public void LeaveThePlayingCardInHandWhileThePlayIsInProgress()
    {
        var setup = Create();
        var cardId = AddCard(setup, Location.Hand);

        var character = CreatePlayingCharacter(setup, cardId);

        Assert.Equal(cardId, character.TopCard);
        Assert.True(CardLocation(setup, cardId).HasFlag(Location.Hand));
        Assert.Contains(cardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(Player0));
    }

    [Fact]
    public void KeepThePlayingCharacterOffTheField()
    {
        var setup = Create();

        var character = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.True(fieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing));
        Assert.DoesNotContain(character.CharacterIdentifier, fieldRepository.GetCharactersInBattleArea(Player0));
        Assert.DoesNotContain(character.CharacterIdentifier, fieldRepository.GetCharactersInBreedingArea(Player0));
    }

    // ---------------------------------------------------------------- cards placed under a Playing character really move

    [Fact]
    public void MoveACardFromHandIntoThePlayingZoneAsSoonAsItIsPlacedUnderTheCharacter()
    {
        // The DigiXros material revealed from the hand.
        var setup = Create();
        var materialId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, materialId), playing);

        Assert.True(added);
        Assert.Single(playing.DigivolutionCards, materialId);
        var location = CardLocation(setup, materialId);
        Assert.True(location.HasFlag(Location.Playing | Location.DigivolutionCard));
        Assert.False(location.HasFlag(Location.Hand));
        Assert.DoesNotContain(materialId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(Player0));
    }

    [Fact]
    public void MoveADigivolutionCardOfAFieldCharacterAwayFromThatCharacterAsSoonAsItIsPlacedUnderTheCharacter()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var materialId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, materialId), playing);

        Assert.True(added);
        Assert.Empty(field.DigivolutionCards);
        Assert.Single(playing.DigivolutionCards, materialId);
        Assert.True(CardLocation(setup, materialId).HasFlag(Location.Playing | Location.DigivolutionCard));
        Assert.Equal(playing.CharacterIdentifier, setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(materialId)!.CharacterIdentifier);
    }

    [Fact]
    public void MoveOnlyTheTopCardOfAFieldCharacterThatHasAStack()
    {
        // Moving a card moves only that card: the field character stays, and its next card becomes its top card.
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 2);
        var movedTop = field.TopCard;
        var nextCard = field.DigivolutionCards[0];
        var lastCard = field.DigivolutionCards[1];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, movedTop), playing);

        Assert.True(added);
        Assert.Equal(nextCard, field.TopCard);
        Assert.Equal(new[] { lastCard }, field.DigivolutionCards);
        Assert.Contains(field.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
        Assert.True(CardLocation(setup, movedTop).HasFlag(Location.Playing | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, nextCard).HasFlag(Location.BattleArea | Location.TopCard));
    }

    [Fact]
    public void DoNothingWhenTheCardIsTheOnlyCardOfAFieldCharacter()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var onlyCard = field.TopCard;
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, onlyCard), playing);

        Assert.False(added);
        Assert.Empty(playing.DigivolutionCards);
        Assert.Equal(onlyCard, field.TopCard);
        Assert.True(CardLocation(setup, onlyCard).HasFlag(Location.BattleArea | Location.TopCard));
    }

    [Fact]
    public void RefuseATokenCard()
    {
        var setup = Create();
        var tokenId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Token), Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, tokenId), playing);

        Assert.False(added);
        Assert.Empty(playing.DigivolutionCards);
    }

    [Fact]
    public void KeepTheOrderCardsWerePlacedUnderTheCharacter()
    {
        var setup = Create();
        var first = AddCard(setup, Location.Hand);
        var second = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, first), playing);
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, second), playing);

        Assert.Equal(new[] { first, second }, playing.DigivolutionCards);
    }

    [Fact]
    public void MoveALinkedCardIntoThePlayingZoneAsSoonAsItIsLinked()
    {
        var setup = Create();
        var linkId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var linked = setup.GetRequiredService<MoveZoneService>().LinkCardsToCharacter([Get(setup, linkId)], playing);

        Assert.Equal(1, linked);
        Assert.Single(playing.LinkedCards, linkId);
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.Playing | Location.LinkedCard));
    }

    // ---------------------------------------------------------------- the play goes ahead

    [Fact]
    public void MoveTheWholeStackOntoTheFieldWhenTheCharacterEntersTheField()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var materialFromHand = AddCard(setup, Location.Hand);
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var materialFromField = field.DigivolutionCards[0];
        var linkId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, playingCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromHand), playing);
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromField), playing);
        moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], playing);

        var entered = moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.True(entered);
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(playing.CharacterIdentifier, fieldRepository.GetCharactersInBattleArea(Player0));
        Assert.False(fieldRepository.GetCharacterLocation(playing.CharacterIdentifier).HasFlag(Location.Playing));
        Assert.True(CardLocation(setup, playingCardId).HasFlag(Location.BattleArea | Location.TopCard));
        Assert.True(CardLocation(setup, materialFromHand).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, materialFromField).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.BattleArea | Location.LinkedCard));
        Assert.Equal(new[] { materialFromHand, materialFromField }, playing.DigivolutionCards);
    }

    // ---------------------------------------------------------------- the play fails

    [Fact]
    public void RemoveThePlayingCharacterWhenThePlayFails()
    {
        // Requirement: the character is removed and not left orphaned.
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, playingCardId);

        var discarded = setup.GetRequiredService<MoveZoneService>().DiscardPlayingCharacters([playing]);

        Assert.Equal(1, discarded);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Null(characterRepository.Get(playing.CharacterIdentifier));
        Assert.Null(characterRepository.GetCharacterFromCard(playingCardId));
        Assert.Equal(Location.Unknown, setup.GetRequiredService<IGameFieldRepository>().GetCharacterLocation(playing.CharacterIdentifier));
    }

    [Fact]
    public void LeaveThePlayingCardInHandWhenThePlayFails()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, playingCardId);

        setup.GetRequiredService<MoveZoneService>().DiscardPlayingCharacters([playing]);

        Assert.True(CardLocation(setup, playingCardId).HasFlag(Location.Hand));
        Assert.Contains(playingCardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(Player0));
    }

    [Fact]
    public void TrashEveryCardPlacedUnderTheCharacterWhenThePlayFails()
    {
        // Rule 7-2-2-11: any cards placed under it are trashed.
        var setup = Create();
        var materialFromHand = AddCard(setup, Location.Hand);
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var materialFromField = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromHand), playing);
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromField), playing);

        moveZoneService.DiscardPlayingCharacters([playing]);

        var trash = setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0).ToList();
        Assert.Contains(materialFromHand, trash);
        Assert.Contains(materialFromField, trash);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Null(characterRepository.GetCharacterFromCard(materialFromHand));
        Assert.Null(characterRepository.GetCharacterFromCard(materialFromField));
    }

    [Fact]
    public void TrashLinkedCardsWhenThePlayFails()
    {
        var setup = Create();
        var linkId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], playing);

        moveZoneService.DiscardPlayingCharacters([playing]);

        Assert.Contains(linkId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact]
    public void LetTheSameCardBePlayedAgainAfterTheFailedPlay()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var first = CreatePlayingCharacter(setup, playingCardId);
        setup.GetRequiredService<MoveZoneService>().DiscardPlayingCharacters([first]);

        var second = CreatePlayingCharacter(setup, playingCardId);

        Assert.Equal(playingCardId, second.TopCard);
        Assert.NotEqual(first.CharacterIdentifier, second.CharacterIdentifier);
    }

    [Fact]
    public void OnlyDiscardTheCharactersItIsGiven()
    {
        var setup = Create();
        var discardedCard = AddCard(setup, Location.Hand);
        var keptCard = AddCard(setup, Location.Hand);
        var keptMaterial = AddCard(setup, Location.Hand);
        var discarded = CreatePlayingCharacter(setup, discardedCard);
        var kept = CreatePlayingCharacter(setup, keptCard);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, keptMaterial), kept);

        moveZoneService.DiscardPlayingCharacters([discarded]);

        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(kept.CharacterIdentifier));
        Assert.True(setup.GetRequiredService<IGameFieldRepository>().GetCharacterLocation(kept.CharacterIdentifier).HasFlag(Location.Playing));
        Assert.True(CardLocation(setup, keptMaterial).HasFlag(Location.Playing | Location.DigivolutionCard));
    }

    [Fact]
    public void DiscardNothingOnceTheCharacterHasEnteredTheField()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, playingCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        var discarded = moveZoneService.DiscardPlayingCharacters([playing]);

        Assert.Equal(0, discarded);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(playing.CharacterIdentifier));
        Assert.True(CardLocation(setup, playingCardId).HasFlag(Location.BattleArea | Location.TopCard));
    }

    [Fact]
    public void DiscardACharacterOnlyOnce()
    {
        var setup = Create();
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        Assert.Equal(1, moveZoneService.DiscardPlayingCharacters([playing]));
        Assert.Equal(0, moveZoneService.DiscardPlayingCharacters([playing]));
    }

    // ---------------------------------------------------------------- helpers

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

    private static Location CardLocation(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(cardId);

    /// <summary>A character on the battle area with the given number of digivolution cards under its top card.</summary>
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
