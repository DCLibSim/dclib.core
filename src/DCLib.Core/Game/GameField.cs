namespace DCLib.Core.Game;

using System.Linq;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;


internal sealed class GameField
{
    private readonly List<GameCardId> deck;

    private readonly List<GameCardId> digiEggDeck;

    private readonly List<GameInstanceId> battleArea;

    private GameInstanceId? breedingArea;

    private readonly List<GameCardId> security;

    private readonly List<GameCardId> trash;

    private readonly List<GameCardId> hand;

    public GameField(Player player, IEnumerable<GameCard> playerCards)
    {
        this.deck = playerCards.Where(c => c.CardLocation == Location.Deck).Select(c => c.FieldId).ToList();
        this.digiEggDeck = playerCards.Where(c => c.CardLocation == Location.DigiEggDeck).Select(c => c.FieldId).ToList();
        this.battleArea = [];
        this.security = [];
        this.trash = [];
        this.hand = [];
        Player = player;
    }

    /// <summary>
    /// The player this field represents.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// Shuffles the player's deck.
    /// </summary>
    public void ShuffleDeck()
    {
        _ = ShuffleLocation(deck);
    }

    /// <summary>
    /// Creates a game instance based off a game card.
    /// </summary>
    /// <param name="gameCard"></param>
    public GameInstance? CreateInstance(GameCard gameCard, Location location)
    {
        if (location is Location.BreedingArea && breedingArea is not null)
        {
            return null;
        }
        else if (location is not Location.BreedingArea and not Location.BattleArea)
        {
            return null;
        }

        gameCard.CardLocation = location;
        var newInstance = new GameInstance
        {
            Location = location,
            TopCard = gameCard
        };
        
        if (location is Location.BattleArea)
        {
            this.battleArea.Add(newInstance);
        }
        else if (location is Location.BreedingArea)
        {
            breedingArea = newInstance;
        }

        return newInstance;
    }

    /// <summary>
    /// Draws a number of cards for the player.
    /// </summary>
    /// <param name="drawNumber">The number of cards to draw.</param>
    /// <returns>The list of cards that were drawn.</returns>
    public IEnumerable<GameCardId> Draw(int drawNumber)
    {
        var cardsToDraw = deck.Take(drawNumber);
        deck.RemoveRange(0, drawNumber);
        hand.AddRange(cardsToDraw);
        return cardsToDraw;
    }

    /// <summary>
    /// Adds a number of cards from the deck to the top of the player's security.
    /// </summary>
    /// <param name="recoverNumber">The number of cards to recover.</param>
    /// <returns>The list of cards that were recovered.</returns>
    public IEnumerable<GameCardId> Recover(int recoverNumber)
    {
        var cardsToRecover = deck.Take(recoverNumber);
        deck.RemoveRange(0, recoverNumber);
        security.InsertRange(0, cardsToRecover);
        return cardsToRecover;
    }

    /// <summary>
    /// Shuffles the zone provided.
    /// </summary>
    /// <param name="zone">The list to shuffle.</param>
    private List<GameCardId> ShuffleLocation(List<GameCardId> zone)
    {
        var rand = new Random();
        for (var i = zone.Count - 1; i > 0; i--)
        {
            var j = rand.Next(0, i + 1);
            (zone[j], zone[i]) = (zone[i], zone[j]);
        }

        return zone;
    }
}