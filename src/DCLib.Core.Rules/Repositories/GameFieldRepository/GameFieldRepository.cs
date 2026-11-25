namespace DCLib.Core.Rules.Repositories.GameFieldRepository;

using System.Collections.Generic;
using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data.Types;
using Models;

internal sealed class GameFieldRepository : IGameFieldRepository
{
    private const Location CharacterZones = Location.Field | Location.Removed | Location.Playing;

    // Flags that are not part of the zone itself. Zone switches ignore them.
    private const Location NonZoneFlags = CharacterZones | Location.Revealed;
    private readonly Dictionary<Player, GameField> playerFields = new();

    // Dictionaries used for quick-lookups of card/instance ownership and location.
    private readonly Dictionary<GameCardId, Player> cardControllers = new();
    private readonly Dictionary<GameCardId, Location> cardLocations = new();
    private readonly Dictionary<GameCharacterId, Player> characterControllers = new();
    private readonly Dictionary<GameCharacterId, Location> characterLocations = new();
    
    public void AddCard(Player player, GameCardId cardId, Location location)
    {
        if (!playerFields.TryGetValue(player, out var field))
        {
            throw new InvalidGameStateException("Player field not found.");
        }

        AddCardInternal(field, player, cardId, location);
    }

    public void AddCharacter(Player player, GameCharacterId characterId, Location location)
    {
        if (!playerFields.TryGetValue(player, out var field))
        {
            throw new InvalidGameStateException("Player field not found.");
        }

        AddCharacterInternal(field, player, characterId, location);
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

            AddCardInternal(field, player, card.GlobalId, location);
        }
    }

    public IEnumerable<GameCharacterId> ClearRemovedCharacters()
    {
        List<GameCharacterId> removed = [];
        foreach (var (player, _) in playerFields)
        {
            ClearRemoved(player);
        }

        return removed;

        void ClearRemoved(Player player)
        {
            foreach (var character in playerFields[player].Removed)
            {
                characterLocations.Remove(character);
            }
        
            removed.AddRange(playerFields[player].Removed);
            playerFields[player].Removed.Clear();
        }
    }

    public IEnumerable<GameCardId> GetCardsInDeck(Player player) => WithoutRevealed(playerFields[player].Deck);

    public IEnumerable<GameCardId> GetCardsInDigiEggDeck(Player player) => WithoutRevealed(playerFields[player].DigiEggDeck);

    public IEnumerable<GameCardId> GetCardsInHand(Player player) => WithoutRevealed(playerFields[player].Hand);

    public IEnumerable<GameCardId> GetCardsInSecurity(Player player) => WithoutRevealed(playerFields[player].Security);

    public IEnumerable<GameCardId> GetCardsInTrash(Player player) => WithoutRevealed(playerFields[player].Trash);

    public Player? GetCardController(GameCardId cardId)
    {
        if (cardControllers.TryGetValue(cardId, out var controller))
        {
            return controller;
        }

        return null;
    }

    public Location GetCardLocation(GameCardId cardId)
        => cardLocations.GetValueOrDefault(cardId, Location.Unknown);
    
    public Player? GetCharacterController(GameCharacterId characterId)
    {
        if (characterControllers.TryGetValue(characterId, out var controller))
        {
            return controller;
        }

        return null;
    }

    public Location GetCharacterLocation(GameCharacterId characterId) =>
        characterLocations.GetValueOrDefault(characterId, Location.Unknown);

    public IEnumerable<GameCharacterId> GetCharactersInBattleArea(Player player)
    {
        return playerFields[player].BattleArea;
    }

    public IEnumerable<GameCharacterId> GetCharactersInBreedingArea(Player player)
    {
        var character = playerFields[player].BreedingArea;
        return character is not null ? [character.Value] : [];
    }

    public bool RevealCard(GameCardId cardId)
    {
        // Every zone can reveal a card, including the trash (a face-up zone) and a character's stack on the field.
        if (!cardLocations.TryGetValue(cardId, out var location) || location.HasFlag(Location.Revealed))
        {
            return false;
        }

        // The card stays in its zone's list, so unrevealing it puts it back in the same position.
        cardLocations[cardId] = location | Location.Revealed;
        return true;
    }

    public bool UnrevealCard(GameCardId cardId)
    {
        if (!cardLocations.TryGetValue(cardId, out var location) || !location.HasFlag(Location.Revealed))
        {
            return false;
        }

        cardLocations[cardId] = location & ~Location.Revealed;
        return true;
    }

    public bool MoveCard(GameCardId cardId, Location newLocation, int index = FieldIndex.Last)
    {
        if (!cardControllers.TryGetValue(cardId, out var owner))
        {
            throw new InvalidGameStateException("Card owner not found.");
        }

        var field = playerFields[owner];

        RemoveCardInternal(field, cardId, cardLocations[cardId]);
        AddCardInternal(field, owner, cardId, newLocation, index);

        return true;
    }

    public bool MoveCharacter(GameCharacterId characterId, Location newLocation)
    {
        if (!characterLocations.TryGetValue(characterId, out var oldLocation))
        {
            throw new InvalidGameStateException("Character not found.");
        }

        var owner = playerFields.Values
            .FirstOrDefault(f => f.BreedingArea == characterId || f.BattleArea.Contains(characterId) || f.Removed.Contains(characterId) || f.Playing.Contains(characterId)) ?
            .Player;
        if (!owner.HasValue)
        {
            throw new InvalidGameStateException("Character owner not found.");
        }

        var field = playerFields[owner.Value];

        RemoveCharacterInternal(field, characterId, oldLocation);
        AddCharacterInternal(field, field.Player, characterId, newLocation);

        return true;
    }

    public bool RemoveCard(GameCardId cardId)
    {
        if (!cardControllers.TryGetValue(cardId, out var owner))
        {
            return false;
        }

        var field = playerFields[owner];
        RemoveCardInternal(field, cardId, cardLocations[cardId]);
        return true;
    }

    public bool RemoveCharacter(GameCharacterId characterId)
    {
        if (!characterLocations.TryGetValue(characterId, out var location))
        {
            return false;
        }

        var owner = playerFields.Values
            .FirstOrDefault(f => f.BreedingArea == characterId || f.BattleArea.Contains(characterId) || f.Playing.Contains(characterId))?
            .Player;
        if (!owner.HasValue)
        {
            return false;
        }

        var field = playerFields[owner.Value];
        RemoveCharacterInternal(field, characterId, location);
        return true;
    }

    public void ShuffleDeck(Player player)
    {
        var deckOrder = playerFields[player].Deck.Shuffle();
        playerFields[player].Deck.Clear();
        playerFields[player].Deck.AddRange(deckOrder);
    }

    private void AddCardInternal(GameField field, Player player, GameCardId cardId, Location location, int index = -1)
    {
        switch (location & ~NonZoneFlags)
        {
            case Location.Deck:
                if (index < 0 || index >= field.Deck.Count)
                {
                    field.Deck.Add(cardId);
                }
                else
                {
                    field.Deck.Insert(index, cardId);
                }
                
                break;
            case Location.DigiEggDeck:
                if (index < 0 || index >= field.DigiEggDeck.Count)
                {
                    field.DigiEggDeck.Add(cardId);
                }
                else
                {
                    field.DigiEggDeck.Insert(index, cardId);
                }
                
                break;
            case Location.Hand:
                field.Hand.Add(cardId);
                break;
            case Location.Security:
                // Index 0 is the top of the stack. A negative or past-the-end index means the bottom.
                if (index < 0 || index >= field.Security.Count)
                {
                    field.Security.Add(cardId);
                }
                else
                {
                    field.Security.Insert(index, cardId);
                }

                break;
            case Location.Trash:
                field.Trash.Add(cardId);
                break;
            case Location.DigivolutionCard:
            case Location.LinkedCard:
            case Location.TopCard:
                field.CharacterCards.Add(cardId);
                break;
            case Location.Unknown:
            case Location.AllZones:
            default:
                throw new InvalidGameStateException($"Unknown card location: {location}");
        }

        cardControllers[cardId] = player;

        // Adding a card never reveals it. Only RevealCard does.
        cardLocations[cardId] = location & ~Location.Revealed;
    }

    private void AddCharacterInternal(GameField field, Player controller, GameCharacterId characterId, Location location)
    {
        switch (location & CharacterZones)
        {
            case Location.BreedingArea:
                if (field.BreedingArea.HasValue)
                {
                    throw new InvalidGameOperationException("Breeding area already occupied, cannot add to Breeding Area.");
                }

                field.BreedingArea = characterId;
                break;
            case Location.BattleArea:
                field.BattleArea.Add(characterId);
                break;
            case Location.Removed:
                field.Removed.Add(characterId);
                break;
            case Location.Playing:
                field.Playing.Add(characterId);
                break;
            default:
                throw new InvalidGameOperationException($"Invalid character location {location}.");
        }

        characterControllers.Add(characterId, controller);
        characterLocations[characterId] = location;
    }

    private void RemoveCardInternal(GameField field, GameCardId cardId, Location location)
    {
        switch (location & ~NonZoneFlags)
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
            case Location.TopCard:
                field.CharacterCards.Remove(cardId);
                break;
            case Location.Unknown:
            case Location.AllZones:
            default:
                throw new InvalidGameStateException($"Unknown card location: {location}");
        }

        cardControllers.Remove(cardId);
        cardLocations.Remove(cardId);
    }

    private void RemoveCharacterInternal(GameField field, GameCharacterId characterId, Location location)
    {
        switch (location & CharacterZones)
        {
            case Location.BreedingArea:
                field.BreedingArea = null;
                break;
            case Location.BattleArea:
                field.BattleArea.Remove(characterId);
                break;
            case Location.Removed:
                field.Removed.Remove(characterId);
                break;
            case Location.Playing:
                field.Playing.Remove(characterId);
                break;
        }

        characterControllers.Remove(characterId);
        characterLocations.Remove(characterId);
    }

    private IEnumerable<GameCardId> WithoutRevealed(IEnumerable<GameCardId> zone) =>
        zone.Where(cardId => !cardLocations.GetValueOrDefault(cardId, Location.Unknown).HasFlag(Location.Revealed));
}