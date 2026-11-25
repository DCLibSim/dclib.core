namespace DCLib.Core.Rules.BaseQueryServices.Field;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;

/// <summary>
/// A service for querying the game field for entities matching certain criteria.
/// </summary>
internal sealed class QueryFieldService : IQueryFieldService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public QueryFieldService(
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public IEnumerable<GameCard> GetCardsFromStack(
        GameCharacterId gameCharacterId,
        Location stackLocation,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null)
    {
        var character = gameCharacterRepository.Get(gameCharacterId);
        if (character is null)
        {
            return [];
        }

        // Get all cards from the specified locations.
        var cardIds = new HashSet<GameCardId>();
        if (stackLocation.HasFlag(Location.TopCard))
        {
            cardIds.Add(character.TopCard);
        }
        
        if (stackLocation.HasFlag(Location.DigivolutionCard))
        {
            cardIds.UnionWith(character.DigivolutionCards);
        }
        
        if (stackLocation.HasFlag(Location.LinkedCard))
        {
            cardIds.UnionWith(character.LinkedCards);
        }

        
        if (exclude is not null)
        {
            // Remove cards whose Ids were asked to be excluded.
            cardIds.ExceptWith(exclude);
        }

        // Get all the Game Cards and remove null values.
        var result = cardIds.Select(gameCardRepository.Get)
            .OfType<GameCard>();

        // If a filter is applied, filter down the results.
        return filter is not null
            ? result.Where(filter)
            : result;
    }

    public int GetLocationCardCount(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null)
    {
        return GetMatchingCards(
            referencePlayer: referencePlayer,
            locationSelf: locationSelf,
            locationOpponent: locationOpponent,
            filter: filter,
            exclude: exclude).Count();
    }
    
    public int GetLocationCharacterCount(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCharacter, bool>? filter = null,
        IEnumerable<GameCharacterId>? exclude = null)
    {
        return GetMatchingCharacters(
            referencePlayer: referencePlayer,
            locationSelf: locationSelf,
            locationOpponent: locationOpponent,
            filter: filter,
            exclude: exclude).Count();
    }
    
    public IEnumerable<GameCard> GetMatchingCards(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null
    )
    {
        return GetMatchingCardsByLocations(referencePlayer, locationSelf, locationOpponent, filter, exclude, includeRevealed: false);
    }

    public IEnumerable<GameCard> GetMatchingCardsForAppliedEffects(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null)
    {
        return GetMatchingCardsByLocations(referencePlayer, locationSelf, locationOpponent, filter, exclude, includeRevealed: true);
    }

    private IEnumerable<GameCard> GetMatchingCardsByLocations(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter,
        IEnumerable<GameCardId>? exclude,
        bool includeRevealed)
    {
        var cardIds = new HashSet<GameCardId>();
        
        if (locationSelf != Location.Unknown)
        {
            // Get the cards for the reference player.
            cardIds.UnionWith(
                GetCardsInLocations(referencePlayer, locationSelf, includeRevealed)
            );
        }
        
        if (locationOpponent is not Location.Unknown)
        {
            // Get the cards for the reference player's opponent.
            var opponent = Player.InvertPlayer(referencePlayer);
            cardIds.UnionWith(
                GetCardsInLocations(opponent, locationOpponent, includeRevealed)
            );
        }
        
        if (exclude is not null)
        {
            // Remove cards whose Ids were asked to be excluded.
            cardIds.ExceptWith(exclude);
        }

        // Get all the Game Cards and remove null values.
        var result = cardIds.Select(gameCardRepository.Get)
            .OfType<GameCard>();

        // If a filter is applied, filter down the results.
        return filter is not null
            ? result.Where(filter)
            : result;
    }

    public IEnumerable<GameCharacter> GetMatchingCharacters(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCharacter, bool>? filter = null,
        IEnumerable<GameCharacterId>? exclude = null)
    {
        var characterIds = new HashSet<GameCharacterId>();
        
        if (locationSelf is not Location.Unknown)
        {
            // Get the characters in the specified locations for the reference player.
            characterIds.UnionWith(
                GetCharactersInLocations(referencePlayer, locationSelf)
            );
        }
        
        if (locationOpponent is not Location.Unknown)
        {
            // Get the characters in the specified locations for the reference player's opponent.
            var opponent = Player.InvertPlayer(referencePlayer);
            characterIds.UnionWith(
                GetCharactersInLocations(opponent, locationOpponent)
            );
        }
        
        if (exclude is not null)
        {
            // Remove Characters whose IDs were asked to be excluded.
            characterIds.ExceptWith(exclude);
        }
        
        // Get the game characters and remove null values.
        var results = characterIds.Select(gameCharacterRepository.Get)
            .OfType<GameCharacter>();

        // Filter down characters if a filter is applied.
        return filter is not null
            ? results.Where(filter)
            : results;
    }

    public bool IsExistingCards(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        int minimumCount = 1,
        IEnumerable<GameCardId>? exclude = null)
    {
        var count = 0;
        if (locationSelf != Location.Unknown)
        {
            // Count the cards for the reference player.
            var playerCards = GetCardsInLocations(referencePlayer, locationSelf)
                .Except(exclude ?? [])
                .Select(gameCardRepository.Get)
                .OfType<GameCard>();
            count += filter is not null
                ? playerCards.Count(filter)
                : playerCards.Count();
            
            // If only the player's cards fulfil the count, ignore grabbing the opponent's cards.
            if (count >= minimumCount)
            {
                return true;
            }
        }
        
        if (locationOpponent != Location.Unknown)
        {
            // Count the cards for the opponent.
            var oppCards = GetCardsInLocations(Player.InvertPlayer(referencePlayer), locationSelf)
                .Except(exclude ?? [])
                .Select(gameCardRepository.Get)
                .OfType<GameCard>();
            count += filter is not null
                ? oppCards.Count(filter)
                : oppCards.Count();

        }

        return count >= minimumCount;
    }
    
    public bool IsExistingCharacter(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCharacter, bool>? filter = null,
        int minimumCount = 1,
        IEnumerable<GameCharacterId>? exclude = null)
    {
        var count = 0;
        if (locationSelf != Location.Unknown)
        {
            // Count the cards for the reference player.
            var playerCards = GetCharactersInLocations(referencePlayer, locationSelf)
                .Except(exclude ?? [])
                .Select(gameCharacterRepository.Get)
                .OfType<GameCharacter>();
            count += filter is not null
                ? playerCards.Count(filter)
                : playerCards.Count();
            
            // If only the player's cards fulfil the count, ignore grabbing the opponent's cards.
            if (count > minimumCount)
            {
                return true;
            }
        }
        
        if (locationOpponent != Location.Unknown)
        {
            // Count the cards for the opponent.
            var oppCards = GetCharactersInLocations(Player.InvertPlayer(referencePlayer), locationSelf)
                .Except(exclude ?? [])
                .Select(gameCharacterRepository.Get)
                .OfType<GameCharacter>();
            count += filter is not null
                ? oppCards.Count(filter)
                : oppCards.Count();

        }

        return count > minimumCount;
    }

    private IEnumerable<GameCardId> GetCardsInLocations(Player player, Location locations, bool includeRevealed = false)
    {
        if (locations == Location.Unknown)
        {
            return Enumerable.Empty<GameCardId>();
        }

        var allCards = new HashSet<GameCardId>();

        if (locations.HasFlag(Location.Deck))
        {
            allCards.UnionWith(gameFieldRepository.GetCardsInDeck(player));
        }

        if (locations.HasFlag(Location.DigiEggDeck))
        {
            allCards.UnionWith(gameFieldRepository.GetCardsInDigiEggDeck(player));
        }

        if (locations.HasFlag(Location.Hand))
        {
            allCards.UnionWith(gameFieldRepository.GetCardsInHand(player));
        }

        if (locations.HasFlag(Location.Security))
        {
            allCards.UnionWith(gameFieldRepository.GetCardsInSecurity(player));
        }

        if (locations.HasFlag(Location.Trash))
        {
            allCards.UnionWith(gameFieldRepository.GetCardsInTrash(player));
        }

        if (locations.HasFlag(Location.BattleArea))
        {
            var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                .SelectMany(i => gameCharacterRepository.GetAllCardsInCharacter(i) ?? []);
            allCards.UnionWith(cards);
        }

        if (locations.HasFlag(Location.BreedingArea))
        {
            var cards = gameFieldRepository.GetCharactersInBreedingArea(player)
                .SelectMany(i => gameCharacterRepository.GetAllCardsInCharacter(i) ?? []);
            allCards.UnionWith(cards);
        }

        if (locations.HasFlag(Location.DigivolutionCard))
        {
            var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                .SelectMany(i => gameCharacterRepository.GetDigivolutionCards(i) ?? []);
            allCards.UnionWith(cards);
        }

        if (locations.HasFlag(Location.DigivolutionCard))
        {
            var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                .SelectMany(i => gameCharacterRepository.GetLinkedCards(i) ?? []);
            allCards.UnionWith(cards);
        }

        if (locations.HasFlag(Location.TopCard))
        {
            var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                .Select(i => gameCharacterRepository.GetTopCard(i)!.Value);
            allCards.UnionWith(cards);
        }

        if (!includeRevealed)
        {
            allCards.RemoveWhere(cardId => gameFieldRepository.GetCardLocation(cardId).HasFlag(Location.Revealed));
        }

        return allCards;
    }

    private IEnumerable<GameCharacterId> GetCharactersInLocations(Player player, Location locations)
    {
        if (locations == Location.Unknown)
        {
            return Enumerable.Empty<GameCharacterId>();
        }

        var allCharacters = new HashSet<GameCharacterId>();

        if (locations.HasFlag(Location.BattleArea))
        {
            allCharacters.UnionWith(
                gameFieldRepository.GetCharactersInBattleArea(player)
            );
        }

        if (locations.HasFlag(Location.BreedingArea))
        {
            allCharacters.UnionWith(
                gameFieldRepository.GetCharactersInBreedingArea(player)
            );
        }

        return allCharacters;
    }
}