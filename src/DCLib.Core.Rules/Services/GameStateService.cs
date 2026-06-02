namespace DCLib.Core.Rules.Services;

using System;
using Abstractions.Models;
using Abstractions.Types;
using AtomicActions;
using FieldQueryUtilities;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;
using Abstractions.Services.GameStateService.Types;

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
    private readonly AtomicActionService atomicActionService;
    private readonly MoveZoneService moveZoneService;
    private readonly QueryFieldService queryFieldService;

    public GameStateService(
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        AtomicActionService atomicActionService,
        MoveZoneService moveZoneService,
        QueryFieldService queryFieldService)
    {
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.atomicActionService = atomicActionService;
        this.moveZoneService = moveZoneService;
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
        return moveZoneService.DrawCards(player, number);
    }

    public AttackStep? GetAttackStep() => gameStateRepository.GetAttackState()?.Step;

    public GameCharacterId? GetAttacker() => gameStateRepository.GetAttackState()?.Attacker;

    public GameCharacterId? GetAttackTarget() => gameStateRepository.GetAttackState()?.Target;

    public Player? GetAttackTargetPlayer() => gameStateRepository.GetAttackState()?.TargetPlayer;

    public IEnumerable<GameCard> GetMatchingCards(
        Func<GameCard, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCard>? exclude = null,
        params object?[] filterArgs
    )
    {
        var results = queryFieldService.GetMatchingCards(
            referencePlayer: referencePlayer,
            locationSelf: locationSelf,
            locationOpponent: locationOpponent,
            filter: filter is not null ? (c) => filter(c, filterArgs) : null,
            exclude: exclude?.Select(c => c.FieldId));
        return results;
    }

    public IEnumerable<GameCharacter> GetMatchingCharacters(
        Func<GameCharacter, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacter>? exclude = null,
        params object?[] filterArgs)
    {
        var results = queryFieldService.GetMatchingCharacters(
            referencePlayer: referencePlayer,
            locationSelf: locationSelf,
            locationOpponent: locationOpponent,
            filter: filter is not null ? (c) => filter(c, filterArgs) : null,
            exclude: exclude?.Select(c => c.CharacterIdentifier));
        return results;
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
        return atomicActionService.PayCost(player, cost);
    }

    public bool SetMemory(Player player, int newMemory)
    {
        return atomicActionService.SetMemory(player, newMemory);
    }
}
