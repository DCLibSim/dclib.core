namespace DCLib.Core.Rules.Services;

using System;
using Abstractions.Models;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using FieldQueryUtilities;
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
    private readonly QueryFieldService queryFieldService;
    private readonly IGameCharacterRepository gameCharacterRepository;

    public GameStateService(
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        QueryFieldService queryFieldService)
    {
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.queryFieldService = queryFieldService;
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
        var results = queryFieldService.GetMatchingCards(
            referencePlayer: referencePlayer,
            locationSelf: locationSelf,
            locationOpponent: locationOpponent,
            filter: filter is not null ? (c) => filter(c.FieldId, filterArgs) : null,
            exclude: exclude);
        return results.Select(c => c.FieldId);
    }

    public IEnumerable<GameCharacterId> GetMatchingCharacters(
        Func<GameCharacterId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacterId>? exclude = null,
        params object?[] filterArgs)
    {
        var results = queryFieldService.GetMatchingCharacters(
            referencePlayer: referencePlayer,
            locationSelf: locationSelf,
            locationOpponent: locationOpponent,
            filter: filter is not null ? (c) => filter(c.CharacterIdentifier, filterArgs) : null,
            exclude: exclude);
        return results.Select(c => c.CharacterIdentifier);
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
