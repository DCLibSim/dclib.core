namespace DCLib.Core.Game;

using System.Linq;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;

internal class GameField
{
    private readonly List<GameCardId> deck;

    private readonly List<GameCardId> digiEggDeck;

    private readonly List<GameCardId> security;

    private readonly List<GameCardId> trash;

    private readonly List<GameCardId> hand;

    public GameField(Player player, IEnumerable<GameCardId> playerCards)
    {
        this.deck = playerCards.Where(c => c.CardLocation == Location.Deck).Select(c => c.FieldId).ToList();
        this.digiEggDeck = playerCards.Where(c => c.CardLocation == Location.DigiEggDeck).Select(c => c.FieldId).ToList();
        this.BattleArea = [];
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
    /// The unique identifier of the game instance that exists in the breeding area.
    /// </summary>
    public GameInstanceId? BreedingArea { get; set; }

    /// <summary>
    /// The list of game instances in the battle area for the player.
    /// </summary>
    public List<GameInstanceId> BattleArea { get; }

    /// <summary>
    /// Shuffles the player's deck.
    /// </summary>
    public void ShuffleDeck()
    {
        _ = ShuffleLocation(deck);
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

    public bool MoveCard(GameCardId card, Location location)
    {
        var cardLocation = 
        
        switch (location)
        {
            case Location.Deck:
                break;
            case Location.DigiEggDeck:
                break;
            case Location.Hand:
                break;
            case Location.BreedingArea:
                break;
            case Location.BattleArea:
                break;
            case Location.Field:
                break;
            case Location.Instance:
                break;
            case Location.DigivolutionCard:
                break;
            case Location.LinkedCard:
                break;
            case Location.Security:
                break;
            case Location.Trash:
                break;
            case Location.AllZones:
                break;
            case Location.Unknown:
            case Location.Revealed:
            default:
                return false;
        }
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
    
    public IEnumerable<GameCardId> TrashCards(params GameCardId[] cardsToTrash)
    {
        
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