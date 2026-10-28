namespace DCLib.Core.Rules.Services;

using System;
using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;
using AtomicActions.Character;
using AtomicActions.Move;
using DerivedQueryServices.Characters;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal sealed class GameStateService : IGameStateService
{
    private readonly QueryCharacterService queryCharacterService;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly CharacterActionService characterActionService;
    private readonly MoveZoneService moveZoneService;

    public GameStateService(
        QueryCharacterService queryCharacterService,
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        CharacterActionService characterActionService,
        MoveZoneService moveZoneService)
    {
        this.queryCharacterService = queryCharacterService;
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.characterActionService = characterActionService;
        this.moveZoneService = moveZoneService;
    }

    public void InitializePlayerFields()
    {
        gameFieldRepository.AddPlayerField(new Player(0), []);
        gameFieldRepository.AddPlayerField(new Player(1), []);
    }

    public bool CanPayCost(Player player, int cost) => gameStateRepository.CanPayCost(player, cost);

    public int DrawCards(Player player, int number) => moveZoneService.DrawCards(player, number);

    public AttackStep? GetAttackStep() => gameStateRepository.GetAttackState()?.Step;

    public GameCharacter? GetAttacker()
    {
        var attacker = gameStateRepository.GetAttackState()?.Attacker;
        if (attacker is null)
        {
            return null;
        }

        return queryCharacterService.GetCharacter(attacker.Value);
    }

    public GameCard? GetAttackSecurityCheck()
    {
        var securityCheckCard = gameStateRepository.GetAttackState()?.CurrentSecurityCheck;
        return securityCheckCard  is not null
            ? gameCardRepository.Get(securityCheckCard.Value)
            : null;
    }

    public int? GetAttackSecurityCheckCount()
    {
        return gameStateRepository.GetAttackState()?.SecurityCheckCount;
    }
    
    public GameCharacter? GetAttackTarget()
    {
        var attacker = gameStateRepository.GetAttackState()?.Target;
        if (attacker is null)
        {
            return null;
        }

        return queryCharacterService.GetCharacter(attacker.Value);
    }
    public Player? GetAttackTargetPlayer() => gameStateRepository.GetAttackState()?.TargetPlayer;

    public (GameCharacterId? Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step, Player AttackingPlayer, Player DefendingPlayer) GetAttackState()
    {
        return gameStateRepository.GetAttackState()?.Deconstruct()
            ?? throw new InvalidOperationException("");
    }

    public int GetMemory(Player player) => gameStateRepository.GetMemory(player);

    public bool ShuffleDeck(Player player)
    {
        gameFieldRepository.ShuffleDeck(player);
        return true;
    }

    public Player GetTurnPlayer() => gameStateRepository.GetTurnPlayer();

    public (TurnPhase phase, int phaseStep) GetTurnPhase() =>
        (gameStateRepository.GetTurnPhase(), gameStateRepository.GetTurnPhaseStep());
}
