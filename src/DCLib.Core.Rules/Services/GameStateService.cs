namespace DCLib.Core.Rules.Services;

using System;
using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;
using AtomicActions;
using FieldQueryUtilities;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;
using Repositories.GameStateRepository.Models;

internal sealed class GameStateService : IGameStateService
{
    private readonly CharacterQueryService characterService;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly AtomicActionService atomicActionService;
    private readonly MoveZoneService moveZoneService;
    private readonly QueryFieldService queryFieldService;

    public GameStateService(
        CharacterQueryService characterService,
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        AtomicActionService atomicActionService,
        MoveZoneService moveZoneService,
        QueryFieldService queryFieldService)
    {
        this.characterService = characterService;
        this.gameCardRepository = gameCardRepository;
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

        return characterService.GetCharacter(attacker.Value);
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

        return characterService.GetCharacter(attacker.Value);
    }
    public Player? GetAttackTargetPlayer() => gameStateRepository.GetAttackState()?.TargetPlayer;

    public (GameCharacterId? Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step, Player AttackingPlayer, Player DefendingPlayer) GetAttackState()
    {
        return gameStateRepository.GetAttackState()?.Deconstruct()
            ?? throw new InvalidOperationException("");
    }

    public GameCard? GetTopSecurityCard(Player player)
    {
        var playerSecurity = gameFieldRepository.GetCardsInSecurity(player) ;
        return playerSecurity.Any()
            ? gameCardRepository.Get(playerSecurity.First())
            : null;

    }

    public IEnumerable<GameCard> GetMatchingCards(
        Func<GameCard, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCard>? exclude = null,
        params object?[] filterArgs)
    {
        return queryFieldService.GetMatchingCards(
            referencePlayer,
            locationSelf,
            locationOpponent,
            filter is null ? null : card => filter(card, filterArgs),
            exclude?.Select(card => card.FieldId));
    }

    public IEnumerable<GameCharacter> GetMatchingCharacters(
        Func<GameCharacter, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacter>? exclude = null,
        params object?[] filterArgs)
    {
        return queryFieldService.GetMatchingCharacters(
            referencePlayer,
            locationSelf,
            locationOpponent,
            filter is null ? null : character => filter(character, filterArgs),
            exclude?.Select(character => character.CharacterIdentifier));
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

    public bool PayCost(Player player, int cost) => atomicActionService.PayCost(player, cost);

    public bool SetMemory(Player player, int newMemory) => atomicActionService.SetMemory(player, newMemory);
}
