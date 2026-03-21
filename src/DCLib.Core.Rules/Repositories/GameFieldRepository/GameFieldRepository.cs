namespace DCLib.Core.Rules.Repositories.GameFieldRepository;

using System;
using System.Collections.Generic;
using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data.Types;

internal sealed class GameFieldRepository : IGameFieldRepository
{
    private readonly Dictionary<Player, GameField> playerFields = new();

    // Dictionaries used for quick-lookups of card/instance ownership and location.
    private readonly Dictionary<GameCardId, Player> cardControllers = new();
    private readonly Dictionary<GameCardId, Location> cardLocations = new();
    private readonly Dictionary<GameInstanceId, Player> instanceControllers = new();
    private readonly Dictionary<GameInstanceId, Location> instanceLocations = new();
    
    public void AddCard(Player player, GameCardId cardId, Location location)
    {
        if (!playerFields.TryGetValue(player, out var field))
        {
            throw new InvalidOperationException("Player field not found.");
        }

        AddCardInternal(field, player, cardId, location);
    }

    public void AddInstance(Player player, GameInstanceId instanceId, Location location)
    {
        if (!playerFields.TryGetValue(player, out var field))
        {
            throw new InvalidOperationException("Player field not found.");
        }

        AddInstanceInternal(field, player, instanceId, location);
    }

    public void AddPlayerField(Player player, IEnumerable<GameCard> playerCards)
    {
        var field = new GameField(player);
        playerFields[player] = field;

        foreach (var card in playerCards)
        {
            var location = card.CardData.CardType == CardTypes.DigiEgg
                ? Location.DigiEggDeck
                : Location.Deck;

            AddCardInternal(field, player, card.FieldId, location);
        }
    }

    public IEnumerable<GameCardId> GetCardsInDeck(Player player) => playerFields[player].Deck;

    public IEnumerable<GameCardId> GetCardsInDigiEggDeck(Player player) => playerFields[player].DigiEggDeck;

    public IEnumerable<GameCardId> GetCardsInHand(Player player) => playerFields[player].Hand;

    public IEnumerable<GameCardId> GetCardsInSecurity(Player player) => playerFields[player].Security;

    public IEnumerable<GameCardId> GetCardsInTrash(Player player) => playerFields[player].Trash;

    public Player? GetCardController(GameCardId cardId)
    {
        if (cardControllers.TryGetValue(cardId, out var controller))
        {
            return controller;
        }

        return null;
    }

    public Location GetCardLocation(GameCardId cardId) =>
        cardLocations.GetValueOrDefault(cardId, Location.Unknown);
    
    public Player? GetInstanceController(GameInstanceId instanceId)
    {
        if (instanceControllers.TryGetValue(instanceId, out var controller))
        {
            return controller;
        }

        return null;
    }

    public Location GetInstanceLocation(GameInstanceId instanceId) =>
        instanceLocations.GetValueOrDefault(instanceId, Location.Unknown);

    public IEnumerable<GameInstanceId> GetInstancesInBattleArea(Player player)
    {
        return playerFields[player].BattleArea;
    }

    public IEnumerable<GameInstanceId> GetInstancesInBreedingArea(Player player)
    {
        var instance = playerFields[player].BreedingArea;
        return instance is not null ? [instance.Value] : [];
    }

    public bool MoveCard(GameCardId cardId, Location newLocation)
    {
        if (!cardControllers.TryGetValue(cardId, out var owner))
        {
            throw new InvalidOperationException("Card owner not found.");
        }

        var field = playerFields[owner];

        RemoveCardInternal(field, cardId, cardLocations[cardId]);
        AddCardInternal(field, owner, cardId, newLocation);

        return true;
    }

    public bool MoveInstance(GameInstanceId instanceId, Location newLocation)
    {
        if (!instanceLocations.TryGetValue(instanceId, out var oldLocation))
        {
            throw new InvalidOperationException("Instance not found.");
        }

        var owner = playerFields.Values
            .FirstOrDefault(f => f.BreedingArea == instanceId || f.BattleArea.Contains(instanceId)) ?
            .Player;
        if (!owner.HasValue)
        {
            throw new InvalidOperationException("Instance owner not found.");
        }

        var field = playerFields[owner.Value];

        RemoveInstanceInternal(field, instanceId, oldLocation);
        AddInstanceInternal(field, field.Player, instanceId, newLocation);

        return true;
    }

    public void RemoveCard(GameCardId cardId)
    {
        if (!cardControllers.TryGetValue(cardId, out var owner))
        {
            return;
        }

        var field = playerFields[owner];
        RemoveCardInternal(field, cardId, cardLocations[cardId]);
    }

    public void RemoveInstance(GameInstanceId instanceId)
    {
        if (!instanceLocations.TryGetValue(instanceId, out var location))
        {
            return;
        }

        var owner = playerFields.Values
            .FirstOrDefault(f => f.BreedingArea == instanceId || f.BattleArea.Contains(instanceId))?
            .Player;
        if (!owner.HasValue)
        {
            return;
        }

        var field = playerFields[owner.Value];
        RemoveInstanceInternal(field, instanceId, location);
    }

    public void ShuffleDeck(Player player)
    {
        var deckOrder = playerFields[player].Deck.Shuffle();
        playerFields[player].Deck.Clear();
        playerFields[player].Deck.AddRange(deckOrder);
    }

    private void AddCardInternal(GameField field, Player player, GameCardId cardId, Location location)
    {
        switch (location & ~Location.Field)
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
                field.InstanceCards.Add(cardId);
                break;
            case Location.Unknown:
            case Location.AllZones:
            default:
                throw new InvalidOperationException($"Unknown card location: {location}");
        }

        cardControllers[cardId] = player;
        cardLocations[cardId] = location;
    }

    private void AddInstanceInternal(GameField field, Player controller, GameInstanceId instanceId, Location location)
    {
        switch (location)
        {
            case Location.BreedingArea:
                if (field.BreedingArea.HasValue)
                {
                    throw new InvalidOperationException("Breeding area already occupied.");
                }

                field.BreedingArea = instanceId;
                break;
            case Location.BattleArea:
                field.BattleArea.Add(instanceId);
                break;
            default:
                throw new InvalidOperationException("Invalid instance location.");
        }

        instanceControllers.Add(instanceId, controller);
        instanceLocations[instanceId] = location;
    }

    private void RemoveCardInternal(GameField field, GameCardId cardId, Location location)
    {
        switch (location & ~Location.Field)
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
                field.InstanceCards.Remove(cardId);
                break;
            case Location.Unknown:
            case Location.AllZones:
            default:
                throw new InvalidOperationException($"Unknown card location: {location}");
        }

        cardControllers.Remove(cardId);
        cardLocations.Remove(cardId);
    }

    private void RemoveInstanceInternal(GameField field, GameInstanceId instanceId, Location location)
    {
        switch (location)
        {
            case Location.BreedingArea:
                field.BreedingArea = null;
                break;
            case Location.BattleArea:
                field.BattleArea.Remove(instanceId);
                break;
        }

        instanceControllers.Remove(instanceId);
        instanceLocations.Remove(instanceId);
    }
}
