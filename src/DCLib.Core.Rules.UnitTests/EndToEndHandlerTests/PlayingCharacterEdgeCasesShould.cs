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
/// The awkward cases around playing characters that share, take, or give up cards. The active tests are behaviour that
/// follows from the stated design: a Playing character only holds its cards, nothing moves until it enters the field,
/// and the other character keeps a shared card until then. The skipped tests are rules decisions that have not been
/// confirmed yet; each states the proposed behaviour, so it can be unskipped once agreed.
/// </summary>
public class PlayingCharacterEdgeCasesShould
{
    private static readonly Player Player0 = new(0);

    // ---------------------------------------------------------------- the same card more than once

    [Fact]
    public void HoldACardOnceWhenItIsAddedTwiceWhilePlaying()
    {
        var setup = Create();
        var cardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var card = Get(setup, cardId);

        Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(card, playing));
        Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(card, playing));
        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Single(playing.DigivolutionCards, cardId);
        Assert.True(CardLocation(setup, cardId).HasFlag(Location.BattleArea | Location.DigivolutionCard));
    }

    [Fact]
    public void KeepTheOrderTakenCardsWereAddedIn()
    {
        // Requirement: cards taken from another character keep the order they were added in, not the order they sat in.
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 2);
        var first = field.DigivolutionCards[0];
        var second = field.DigivolutionCards[1];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, second), playing);
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, first), playing);
        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Equal(new[] { second, first }, playing.DigivolutionCards);
        Assert.Empty(field.DigivolutionCards);
    }

    // ---------------------------------------------------------------- failure and cleanup

    [Fact]
    public void LetADiscardedPlaysCardBePlayedAgain()
    {
        // A failed play must leave the card free of the discarded character, so a later play can create a new one for it.
        var setup = Create();
        var cardId = AddCard(setup, Location.Hand);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var firstAttempt = CreatePlayingCharacter(setup, cardId);

        moveZoneService.DiscardPlayingCharacters([firstAttempt]);

        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId));
        var secondAttempt = CreatePlayingCharacter(setup, cardId);
        Assert.Equal(cardId, secondAttempt.TopCard);
    }

    [Fact]
    public void FreeACardThatWasAddedFromHandWhenThePlayingCharacterIsDiscarded()
    {
        var setup = Create();
        var addedCardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, addedCardId), playing);

        moveZoneService.DiscardPlayingCharacters([playing]);

        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(addedCardId));
        Assert.True(CardLocation(setup, addedCardId).HasFlag(Location.Hand));
    }

    [Fact]
    public void DiscardNothingWhenTheCharacterHasAlreadyEnteredTheField()
    {
        var setup = Create();
        var cardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, cardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        var discarded = moveZoneService.DiscardPlayingCharacters([playing]);

        Assert.Equal(0, discarded);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(playing.CharacterIdentifier));
        Assert.True(CardLocation(setup, cardId).HasFlag(Location.BattleArea | Location.TopCard));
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

    // ---------------------------------------------------------------- entering the field

    [Fact]
    public void NotRunQueuedCallsAgainWhenAnEnteredCharacterIsMovedAgain()
    {
        var setup = Create();
        var addedCardId = AddCard(setup, Location.Hand);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, addedCardId), playing);
        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Single(playing.DigivolutionCards, addedCardId);
        Assert.True(CardLocation(setup, addedCardId).HasFlag(Location.BattleArea | Location.DigivolutionCard));
    }

    // ---------------------------------------------------------------- tokens and links

    [Fact]
    public void RefuseATokenCardWhileThePlayIsInProgress()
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
    public void LetAnotherCharactersLinkCardStayWithItUntilThePlayingCharacterEntersTheField()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var linkId = setup.PuzzleHandler.AddCardToCharacter(NewCard(), field.CharacterIdentifier, Location.LinkedCard);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        var linked = moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], playing);

        Assert.Equal(1, linked);
        Assert.Contains(linkId, field.LinkedCards);
        Assert.Equal(field.CharacterIdentifier, characterRepository.GetCharacterFromCard(linkId)!.CharacterIdentifier);

        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Empty(field.LinkedCards);
        Assert.Single(playing.LinkedCards, linkId);
        Assert.Equal(playing.CharacterIdentifier, characterRepository.GetCharacterFromCard(linkId)!.CharacterIdentifier);
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.BattleArea | Location.LinkedCard));
    }

    [Fact]
    public void RefuseToLinkTheOnlyCardOfAnotherCharacter()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var linked = setup.GetRequiredService<MoveZoneService>()
            .LinkCardsToCharacter([Get(setup, field.TopCard)], playing);

        Assert.Equal(0, linked);
        Assert.Empty(playing.LinkedCards);
    }

    // ---------------------------------------------------------------- moving cards between characters already on the field

    [Fact]
    public void MoveADigivolutionCardBetweenTwoCharactersOnTheField()
    {
        // The add no longer needs the caller to detach the card first.
        var setup = Create();
        var from = CreateFieldCharacter(setup, digivolutionCards: 1);
        var to = CreateFieldCharacter(setup, digivolutionCards: 0);
        var cardId = from.DigivolutionCards[0];

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, cardId), to);

        Assert.True(added);
        Assert.Empty(from.DigivolutionCards);
        Assert.Single(to.DigivolutionCards, cardId);
        Assert.Equal(to.CharacterIdentifier, setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId)!.CharacterIdentifier);
    }

    [Fact]
    public void RefuseToMoveTheOnlyCardOfACharacterOnTheField()
    {
        var setup = Create();
        var from = CreateFieldCharacter(setup, digivolutionCards: 0);
        var to = CreateFieldCharacter(setup, digivolutionCards: 0);

        var added = setup.GetRequiredService<MoveZoneService>()
            .AddCardToCharacterBottomDigivolutionCard(Get(setup, from.TopCard), to);

        Assert.False(added);
        Assert.Empty(to.DigivolutionCards);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(from.CharacterIdentifier));
    }

    // ---------------------------------------------------------------- rules decisions still to confirm

    [Fact(Skip = "Needs a decision. Proposed: taking the only card of a character that is itself still playing discards that character, and the taker enters the field without error.")]
    public void DiscardAPlayingCharacterWhoseOnlyCardWasTakenByAnotherPlayingCharacter()
    {
        // Two cards played together, one is added under the other (for example DigiXros).
        var setup = Create();
        var takerCardId = AddCard(setup, Location.Hand);
        var takenCardId = AddCard(setup, Location.Hand);
        var taker = CreatePlayingCharacter(setup, takerCardId);
        var taken = CreatePlayingCharacter(setup, takenCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, takenCardId), taker);

        moveZoneService.MoveCharacterBetweenField(taker, Location.BattleArea);

        Assert.Single(taker.DigivolutionCards, takenCardId);
        Assert.Equal(taker.CharacterIdentifier, setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(takenCardId)!.CharacterIdentifier);
        Assert.Equal(Location.Unknown, setup.GetRequiredService<IGameFieldRepository>().GetCharacterLocation(taken.CharacterIdentifier));
    }

    [Fact(Skip = "Needs a decision. Proposed: when every card of a field character is taken, that character leaves the field and the taker enters without error.")]
    public void RemoveAFieldCharacterWhenAllOfItsCardsAreTaken()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var topId = field.TopCard;
        var digivolutionId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, digivolutionId), playing);
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, topId), playing);

        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Contains(topId, playing.DigivolutionCards);
        Assert.Contains(digivolutionId, playing.DigivolutionCards);
        Assert.DoesNotContain(field.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
    }

    [Fact(Skip = "Needs a decision. Proposed: a second playing character cannot also take a card another playing character already holds; the add returns false.")]
    public void RefuseACardThatAnotherPlayingCharacterAlreadyHolds()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var sharedId = field.DigivolutionCards[0];
        var first = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var second = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, sharedId), first));

        Assert.False(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, sharedId), second));
    }

    [Fact(Skip = "Needs a decision. Proposed: a card that left its character (here, trashed) before the playing character enters the field is dropped from the stack and stays where it went.")]
    public void NotPullASharedCardBackOutOfTheTrashWhenTheCharacterEntersTheField()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var sharedId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, sharedId), playing);
        moveZoneService.TrashCards([Get(setup, sharedId)]);

        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.DoesNotContain(sharedId, playing.DigivolutionCards);
        Assert.True(CardLocation(setup, sharedId).HasFlag(Location.Trash));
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
