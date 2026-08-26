namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;

/// <summary>
/// Provides internal game state operations and full-record field queries.
/// </summary>
internal interface IGameStateService
{
    public void InitializePlayerFields();
    public bool CanPayCost(Player player, int cost);
    public int DrawCards(Player player, int number);
    public (GameCharacterId? Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step, Player AttackingPlayer, Player DefendingPlayer) GetAttackState();
    public AttackStep? GetAttackStep();
    public GameCharacter? GetAttacker();
    public GameCard? GetAttackSecurityCheck();
    public int? GetAttackSecurityCheckCount();
    public GameCharacter? GetAttackTarget();
    public Player? GetAttackTargetPlayer();
    public GameCard? GetTopSecurityCard(Player player);
    public IEnumerable<GameCard> GetMatchingCards(
        Func<GameCard, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCard>? exclude = null,
        params object?[] filterArgs);
    public IEnumerable<GameCharacter> GetMatchingCharacters(
        Func<GameCharacter, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacter>? exclude = null,
        params object?[] filterArgs);
    public int GetMemory(Player player);
    public bool ShuffleDeck(Player player);
    public Player GetTurnPlayer();
    public (TurnPhase phase, int phaseStep) GetTurnPhase();
    public bool PayCost(Player player, int cost);
    public bool SetMemory(Player player, int newMemory);
}
