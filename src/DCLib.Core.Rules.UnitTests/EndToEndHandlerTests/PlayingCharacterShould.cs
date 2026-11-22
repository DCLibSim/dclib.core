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
/// Developer requirement: a character created in the Playing zone (<see cref="Location.Playing"/>) holds its cards,
/// but none of those cards move. They only move, fully, when the character moves onto the field. Cancelling a play
/// discards the character and leaves every card where it was.
/// </summary>
public class PlayingCharacterShould
{
    private static readonly Player Player0 = new(0);

    [Fact]
    public void LeaveTheTopCardWhereItIsWhileThePlayIsInProgress()
    {
        var setup = Create();
        var cardId = AddCard(setup, Location.Hand);

        var character = CreatePlayingCharacter(setup, cardId);

        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.True(fieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing));
        Assert.Equal(cardId, character.TopCard);
        Assert.True(fieldRepository.GetCardLocation(cardId).HasFlag(Location.Hand));
    }

    [Fact]
    public void LeaveCardsAddedUnderThePlayingCharacterWhereTheyAre()
    {
        // Requirement: cards from hand/trash added under a playing character are only part of the character, they do not move.
        var setup = Create();
        var topCardId = AddCard(setup, Location.Hand);
        var handCardId = AddCard(setup, Location.Hand);
        var trashCardId = AddCard(setup, Location.Trash);
        var character = CreatePlayingCharacter(setup, topCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardRepository = setup.GetRequiredService<IGameCardRepository>();

        Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(cardRepository.Get(handCardId)!, character));
        Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(cardRepository.Get(trashCardId)!, character));

        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Equal(new[] { handCardId, trashCardId }, character.DigivolutionCards);
        Assert.True(fieldRepository.GetCardLocation(handCardId).HasFlag(Location.Hand));
        Assert.True(fieldRepository.GetCardLocation(trashCardId).HasFlag(Location.Trash));
    }

    [Fact]
    public void MoveEveryCardWithTheCharacterWhenItEntersTheField()
    {
        var setup = Create();
        var topCardId = AddCard(setup, Location.Hand);
        var handCardId = AddCard(setup, Location.Hand);
        var trashCardId = AddCard(setup, Location.Trash);
        var character = CreatePlayingCharacter(setup, topCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardRepository = setup.GetRequiredService<IGameCardRepository>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(cardRepository.Get(handCardId)!, character);
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(cardRepository.Get(trashCardId)!, character);

        var moved = moveZoneService.MoveCharacterBetweenField(character, Location.BattleArea);

        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.True(moved);
        Assert.False(fieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing));
        Assert.True(fieldRepository.GetCardLocation(topCardId).HasFlag(Location.BattleArea | Location.TopCard));
        Assert.True(fieldRepository.GetCardLocation(handCardId).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(fieldRepository.GetCardLocation(trashCardId).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.DoesNotContain(handCardId, fieldRepository.GetCardsInHand(Player0));
        Assert.DoesNotContain(trashCardId, fieldRepository.GetCardsInTrash(Player0));
    }

    [Fact]
    public void RunAnAddedTopCardAgainWhenTheCharacterEntersTheField()
    {
        // Requirement: the add only touches the character while playing; entering the field runs it again in full,
        // so the added card ends as the top card and the old top card is under it.
        var setup = Create();
        var originalTopId = AddCard(setup, Location.Hand);
        var addedTopId = AddCard(setup, Location.Hand);
        var character = CreatePlayingCharacter(setup, originalTopId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        Assert.True(moveZoneService.AddCardToCharacterTopCard(
            setup.GetRequiredService<IGameCardRepository>().Get(addedTopId)!,
            character));

        Assert.Equal(addedTopId, character.TopCard);
        Assert.Equal(new[] { originalTopId }, character.DigivolutionCards);
        Assert.True(fieldRepository.GetCardLocation(addedTopId).HasFlag(Location.Hand));
        Assert.True(fieldRepository.GetCardLocation(originalTopId).HasFlag(Location.Hand));

        moveZoneService.MoveCharacterBetweenField(character, Location.BattleArea);

        Assert.Equal(addedTopId, character.TopCard);
        Assert.Equal(new[] { originalTopId }, character.DigivolutionCards);
        Assert.True(fieldRepository.GetCardLocation(addedTopId).HasFlag(Location.BattleArea | Location.TopCard));
        Assert.True(fieldRepository.GetCardLocation(originalTopId).HasFlag(Location.BattleArea | Location.DigivolutionCard));
    }

    [Fact]
    public void RunALinkAgainWhenTheCharacterEntersTheField()
    {
        var setup = Create();
        var topCardId = AddCard(setup, Location.Hand);
        var linkCardId = AddCard(setup, Location.Hand);
        var character = CreatePlayingCharacter(setup, topCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        var linked = moveZoneService.LinkCardsToCharacter(
            [setup.GetRequiredService<IGameCardRepository>().Get(linkCardId)!],
            character);

        Assert.Equal(1, linked);
        Assert.Equal(new[] { linkCardId }, character.LinkedCards);
        Assert.True(fieldRepository.GetCardLocation(linkCardId).HasFlag(Location.Hand));

        moveZoneService.MoveCharacterBetweenField(character, Location.BattleArea);

        Assert.Equal(new[] { linkCardId }, character.LinkedCards);
        Assert.True(fieldRepository.GetCardLocation(linkCardId).HasFlag(Location.BattleArea | Location.LinkedCard));
        Assert.DoesNotContain(linkCardId, fieldRepository.GetCardsInHand(Player0));
    }

    [Fact]
    public void LetAnotherCharactersDigivolutionCardStayWithItWhileThePlayIsInProgress()
    {
        // Requirement: a card another character owns can be added to a playing character; both hold it, the owner keeps it until entry.
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var sharedCardId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        var added = moveZoneService.AddCardToCharacterBottomDigivolutionCard(
            setup.GetRequiredService<IGameCardRepository>().Get(sharedCardId)!,
            playing);

        Assert.True(added);
        Assert.Contains(sharedCardId, playing.DigivolutionCards);
        Assert.Contains(sharedCardId, field.DigivolutionCards);
        Assert.Equal(field.CharacterIdentifier, characterRepository.GetCharacterFromCard(sharedCardId)!.CharacterIdentifier);
    }

    [Fact]
    public void HandAnotherCharactersDigivolutionCardOverWhenTheCharacterEntersTheField()
    {
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var sharedCardId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(
            setup.GetRequiredService<IGameCardRepository>().Get(sharedCardId)!,
            playing);

        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        Assert.DoesNotContain(sharedCardId, field.DigivolutionCards);
        Assert.Single(playing.DigivolutionCards, sharedCardId);
        Assert.Equal(playing.CharacterIdentifier, characterRepository.GetCharacterFromCard(sharedCardId)!.CharacterIdentifier);
        Assert.True(setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(sharedCardId)
            .HasFlag(Location.BattleArea | Location.DigivolutionCard));
    }

    [Fact]
    public void HandAnotherCharactersTopCardOverWhenTheCharacterEntersTheField()
    {
        // Requirement: the top card of a character moved under a playing character; the old character's next card becomes its top card.
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var oldTopCardId = field.TopCard;
        var nextTopCardId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        var added = moveZoneService.AddCardToCharacterBottomDigivolutionCard(
            setup.GetRequiredService<IGameCardRepository>().Get(oldTopCardId)!,
            playing);
        Assert.True(added);
        Assert.Equal(oldTopCardId, field.TopCard);

        moveZoneService.MoveCharacterBetweenField(playing, Location.BattleArea);

        Assert.Equal(nextTopCardId, field.TopCard);
        Assert.Empty(field.DigivolutionCards);
        Assert.Single(playing.DigivolutionCards, oldTopCardId);
        Assert.Equal(
            playing.CharacterIdentifier,
            setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(oldTopCardId)!.CharacterIdentifier);
    }

    [Fact]
    public void RefuseTheOnlyCardOfAnotherCharacter()
    {
        // The existing rule: the only card of a character on the field cannot be moved away from it.
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));

        var added = setup.GetRequiredService<MoveZoneService>().AddCardToCharacterBottomDigivolutionCard(
            setup.GetRequiredService<IGameCardRepository>().Get(field.TopCard)!,
            playing);

        Assert.False(added);
        Assert.Empty(playing.DigivolutionCards);
    }

    [Fact]
    public void LeaveASharedCardWithItsCharacterWhenThePlayingCharacterIsDiscarded()
    {
        // Requirement: a failed play leaves the other character exactly as it was.
        var setup = Create();
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var sharedCardId = field.DigivolutionCards[0];
        var playing = CreatePlayingCharacter(setup, AddCard(setup, Location.Hand));
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(
            setup.GetRequiredService<IGameCardRepository>().Get(sharedCardId)!,
            playing);

        moveZoneService.DiscardPlayingCharacters([playing]);

        Assert.Contains(sharedCardId, field.DigivolutionCards);
        Assert.Equal(
            field.CharacterIdentifier,
            setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(sharedCardId)!.CharacterIdentifier);
    }

    [Fact]
    public void LeaveEveryCardWhereItWasWhenThePlayingCharacterIsDiscarded()
    {
        // Requirement: a cancelled play needs no card clean-up, only the character goes away.
        var setup = Create();
        var topCardId = AddCard(setup, Location.Hand);
        var trashCardId = AddCard(setup, Location.Trash);
        var character = CreatePlayingCharacter(setup, topCardId);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        moveZoneService.AddCardToCharacterBottomDigivolutionCard(
            setup.GetRequiredService<IGameCardRepository>().Get(trashCardId)!,
            character);

        var discarded = moveZoneService.DiscardPlayingCharacters([character]);

        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Equal(1, discarded);
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(topCardId));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(trashCardId));
        Assert.True(fieldRepository.GetCardLocation(topCardId).HasFlag(Location.Hand));
        Assert.True(fieldRepository.GetCardLocation(trashCardId).HasFlag(Location.Trash));
    }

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
        setup.GetRequiredService<MoveZoneService>().CreateCharacter(
            setup.GetRequiredService<IGameCardRepository>().Get(cardId)!,
            Player0,
            Location.Playing);
}
