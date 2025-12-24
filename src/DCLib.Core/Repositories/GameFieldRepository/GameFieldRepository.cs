namespace DCLib.Core.Repositories.GameFieldRepository;

using System;
using System.Collections.Generic;
using System.Linq;
using Data.Types;
using Game;
using Game.Models;

internal sealed class GameFieldRepository : IGameFieldRepository
{
    private readonly Dictionary<Player, GameField> playerFields = new();

    // Quick lookup dictionaries
    private readonly Dictionary<GameCardId, Player> cardOwners = new();
    private readonly Dictionary<GameCardId, Location> cardLocations = new();
    private readonly Dictionary<GameInstanceId, Location> instanceLocations = new();
    
    public void AddPlayerField(Player player, IEnumerable<GameCard> playerCards)
    {
        playerFields[player] = new GameField(player);
        
        var mainDeck = playerCards.Where(c => c.CardData.CardType != CardTypes.DigiEgg);
        foreach (var gameCard in mainDeck)
        {
            cardOwners.Add(gameCard.FieldId, player);
            cardLocations.Add(gameCard.FieldId, Location.Deck);
            playerFields[player].Deck.Add(gameCard.FieldId);
        }
        
        var digiEggDeck = playerCards.Where(c => c.CardData.CardType == CardTypes.DigiEgg);
        foreach (var gameCard in digiEggDeck)
        {
            cardOwners.Add(gameCard.FieldId, player);
            cardLocations.Add(gameCard.FieldId, Location.DigiEggDeck);
            playerFields[player].DigiEggDeck.Add(gameCard.FieldId);
        }
    }

    public IEnumerable<GameCardId> GetCardsInDeck(Player player) => playerFields[player].Deck;
    
    public IEnumerable<GameCardId> GetCardsInDigiEggDeck(Player player) => playerFields[player].DigiEggDeck;
    
    public IEnumerable<GameCardId> GetCardsInHand(Player player) => playerFields[player].Hand;
    
    public IEnumerable<GameCardId> GetCardsInSecurity(Player player) => playerFields[player].Security;
    
    public IEnumerable<GameCardId> GetCardsInTrash(Player player) => playerFields[player].Trash;

    public bool MoveCard(GameCardId cardId, Location newLocation)
    {
        if (!cardOwners.TryGetValue(cardId, out var owner))
        {
            throw new InvalidOperationException("Card owner not found.");
        }

        var field = playerFields[owner];

        // Remove from old zone
        var oldLocation = cardLocations[cardId];
        switch (oldLocation)
        {
            case Location.Deck:
                field.Deck.Remove(cardId);
                break;
            case Location.DigiEggDeck:
                field.DigiEggDeck.Remove(cardId);
                break;
            case Location.Hand:
                field.Hand.Remove(cardId);
                break;
            case Location.Security:
                field.Security.Remove(cardId);
                break;
            case Location.Trash:
                field.Trash.Remove(cardId);
                break;
            case Location.DigivolutionCard:
            case Location.LinkedCard:
            case Location.Instance:
                // Leave up to the service to handle these locations.
                break;
            default:
                throw new InvalidOperationException($"Unknown card location: {oldLocation}");
        }

        // Add to new zone
        switch (newLocation)
        {
            case Location.Deck:
                field.Deck.Add(cardId);
                break;
            case Location.DigiEggDeck:
                field.DigiEggDeck.Add(cardId);
                break;
            case Location.Hand:
                field.Hand.Add(cardId);
                break;
            case Location.Security:
                field.Security.Add(cardId);
                break;
            case Location.Trash:
                field.Trash.Add(cardId);
                break;
            case Location.DigivolutionCard:
            case Location.LinkedCard:
            case Location.Instance:
                // Do not add anywhere here, must be added via the service.
                break;
            default:
                throw new InvalidOperationException($"Unknown target location: {newLocation}");
        }

        cardLocations[cardId] = newLocation;
        return true;
    }

    public Location GetCardLocation(GameCardId cardId)
        => cardLocations.GetValueOrDefault(cardId, Location.Unknown);

    public Location GetInstanceLocation(GameInstanceId instanceId)
        => instanceLocations.GetValueOrDefault(instanceId, Location.Unknown);

    public bool MoveInstance(GameInstanceId instanceId, Location newLocation)
    {
        if (!instanceLocations.TryGetValue(instanceId, out var oldLocation))
        {
            throw new NullReferenceException("Instance not found.");
        }

        // Find owner
        var owner = playerFields.Values.FirstOrDefault(f => f.BattleArea.Contains(instanceId) || f.BreedingArea == instanceId)?.Player;
        if (!owner.HasValue)
        {
            throw new NullReferenceException("Owner of instance not found.");
        }

        var field = playerFields[owner.Value];

        // Remove from old zone
        switch (oldLocation)
        {
            case Location.BreedingArea:
                field.BreedingArea = null;
                break;
            case Location.BattleArea:
                field.BattleArea.Remove(instanceId);
                break;
            default:
                throw new InvalidOperationException("Cannot move instance from current location.");
        }

        // Add to new zone
        switch (newLocation)
        {
            case Location.BreedingArea:
                if (field.BreedingArea.HasValue)
                {
                    return false;
                }
                
                field.BreedingArea = instanceId;
                break;
            case Location.BattleArea:
                field.BattleArea.Add(instanceId);
                break;
            default:
                throw new InvalidOperationException("Cannot move instance to this location.");
        }

        instanceLocations[instanceId] = newLocation;
        return true;
    }
}
