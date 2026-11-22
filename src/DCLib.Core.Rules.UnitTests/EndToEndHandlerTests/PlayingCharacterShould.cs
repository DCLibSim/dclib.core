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

    private static GameCardId AddCard(PuzzleHandlerMockCreation setup, Location location) =>
        setup.PuzzleHandler.AddCardToLocation(
            Player0,
            new Card
            {
                SetId = "TEST-001",
                CardType = CardTypes.Digimon,
                Colour = Colour.Red,
                CardName = 1,
                PlayCost = 3,
                DP = 1000,
            },
            location);

    private static GameCharacter CreatePlayingCharacter(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<MoveZoneService>().CreateCharacter(
            setup.GetRequiredService<IGameCardRepository>().Get(cardId)!,
            Player0,
            Location.Playing);
}
