namespace DCLib.Core.Rules.Services;

using System;
using Abstractions.Models;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;
using Repositories.GameCharacterRepository;

/// <summary>
/// Defines the rules and the actions performable by effects on the game state,
/// and not related to a specific card or instance.
/// </summary>
/// <remarks>
/// Would bundle up actions related to the game field and the game state.
/// </remarks>
internal sealed class GameStateService : IGameStateService
{
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;

    public GameStateService(
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public void InitializePlayerFields()
    {
        gameFieldRepository.AddPlayerField(new Player(0), []);
        gameFieldRepository.AddPlayerField(new Player(1), []);
    }

    public bool CanPayCost(Player player, int cost)
    {
        return gameStateRepository.CanPayCost(player, cost);
    }

    public int DrawCards(Player player, int number)
    {
        // Enforce legality of drawing cards.

        // Draw any number of cards from the top of the deck up to number.
        var topCards = gameFieldRepository.GetCardsInDeck(player).Take(number);
        var moved = topCards.Select(c => gameFieldRepository.MoveCard(c, Location.Hand));
        return moved.Count(s => s);
        
        // TODO: Trigger events from changes in memory.
    }

    public IEnumerable<GameCardId> GetMatchingCards(
        Func<GameCardId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCardId>? exclude = null,
        params object?[] filterArgs
    )
    {
        var results = new HashSet<GameCardId>();

        if (locationSelf != Location.Unknown)
        {
            results.UnionWith(
                GetCardsInLocations(referencePlayer, locationSelf)
            );
        }

        if (locationOpponent != Location.Unknown)
        {
            var opponent = Player.InvertPlayer(referencePlayer);
            results.UnionWith(
                GetCardsInLocations(opponent, locationOpponent)
            );
        }

        if (exclude is not null)
        {
            results.ExceptWith(exclude);
        }

        if (filter is not null)
        {
            results.RemoveWhere(card => !filter(card, filterArgs));
        }

        return results;

        IEnumerable<GameCardId> GetCardsInLocations(Player player, Location locations)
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

            return allCards;
        }
    }

    public IEnumerable<GameCharacterId> GetMatchingCharacters(
        Func<GameCharacterId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacterId>? exclude = null,
        params object?[] filterArgs)
    {
        var results = new HashSet<GameCharacterId>();

        if (locationSelf != Location.Unknown)
        {
            results.UnionWith(
                GetCharactersInLocations(referencePlayer, locationSelf)
            );
        }

        if (locationOpponent != Location.Unknown)
        {
            var opponent = Player.InvertPlayer(referencePlayer);
            results.UnionWith(
                GetCharactersInLocations(opponent, locationOpponent)
            );
        }

        if (exclude is not null)
        {
            results.ExceptWith(exclude);
        }

        if (filter is not null)
        {
            results.RemoveWhere(character => !filter(character, filterArgs));
        }

        return results;

        IEnumerable<GameCharacterId> GetCharactersInLocations(Player player, Location locations)
        {
            if (locations == Location.Unknown)
                return Enumerable.Empty<GameCharacterId>();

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

    public int GetMemory(Player player)
    {
        return gameStateRepository.GetMemory(player);
    }

    public bool ShuffleDeck(Player player)
    {
        // Shuffling the deck does not update the field state for the clients, because
        // the clients should have no knowledge as to the order of their deck.
        gameFieldRepository.ShuffleDeck(player);
        return true;
    }

    public Player GetTurnPlayer()
    {
        return gameStateRepository.GetTurnPlayer();
    }

    public (TurnPhase phase, int phaseStep) GetTurnPhase()
    {
        return (gameStateRepository.GetTurnPhase(), gameStateRepository.GetTurnPhaseStep());
    }

    public bool PayCost(Player player, int cost)
    {
        if (!gameStateRepository.CanPayCost(player, cost))
        {
            return false;
        }

        gameStateRepository.AddMemory(player, -cost);
        
        // TODO: Trigger events from changes in memory.
        return true;
    }

    public bool SetMemory(Player player, int newMemory)
    {
        return gameStateRepository.SetMemory(player, newMemory);
        
        // TODO: Trigger events from changes in memory.
    }
}
