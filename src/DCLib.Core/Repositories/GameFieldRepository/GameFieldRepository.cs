namespace DCLib.Core.Repositories.GameFieldRepository;

using Data.Types;
using Game;
using Game.Models;

internal sealed class GameFieldRepository
{
    private Dictionary<Player, GameField> playerFields = new();
    
    Dictionary<GameCardId, Player> cardOwners = new();
    
    Dictionary<GameCardId, Location> cardLocations = new();

    public GameFieldRepository()
    {
    }

    public bool MoveCard(GameCardId cardId, Location location)
    {
        // Remove card from current location.
        var currentLocation = cardLocations[cardId];
        var owner = cardOwners[cardId];
        if (currentLocation.HasFlag(Location.Deck))
        {
            playerFields[owner].Deck.Remove(cardId);
        }

        if (currentLocation.HasFlag(Location.DigiEggDeck))
        {
            playerFields[owner].DigiEggDeck.Remove(cardId);
        }

        if (currentLocation.HasFlag(Location.Hand))
        {
            playerFields[owner].Hand.Remove(cardId);
        }

        if (currentLocation.HasFlag(Location.Instance))
        {
            throw new InvalidOperationException("Cannot move top stacked card from field using this method.");
        }

        if (currentLocation.HasFlag(Location.DigivolutionCard))
        {
            // Find the instance that has this digivolution card.
            // Remove the card from the instance's stack.
        }

        if (currentLocation.HasFlag(Location.LinkedCard))
        {
            // Find the instance that has this digivolution card.
            // Remove the card from the instance's stack.
        }

        if (currentLocation.HasFlag(Location.Security))
        {
            playerFields[owner].Security.Remove(cardId);
        }

        if (currentLocation.HasFlag(Location.Trash))
        {
            playerFields[owner].Trash.Remove(cardId);
        }
    }

    public Location GetCardLocation(GameCardId cardId)
    {
        
    }
}