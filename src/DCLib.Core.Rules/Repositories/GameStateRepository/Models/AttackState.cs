namespace DCLib.Core.Rules.Repositories.GameStateRepository.Models;

using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;

/// <summary>
/// Game State properties of an attack.
/// </summary>
/// <param name="attacker">The character making the attack.</param>
/// <param name="target">The character the attack was made against.</param>
/// <param name="targetPlayer">If the attack is targeted at a player instead of the character.</param>
/// <param name="step">The step of the attack we are currently in.</param>
internal sealed class AttackState(GameCharacterId attacker, GameCharacterId? target, Player? targetPlayer, AttackStep step, int securityCheckCount = 0, GameCardId? currentSecurityCheck = null)
{
    /// <summary>
    /// The character making the attack.
    /// </summary>
    public GameCharacterId Attacker { get; init; } = attacker;

    /// <summary>
    /// The character the attack was made against.
    /// </summary>
    public GameCharacterId? Target { get; set; } = target;

    /// <summary>
    /// If the attack is targeted at a player instead of the character.
    /// </summary>
    public Player? TargetPlayer { get; set; } = targetPlayer;

    /// <summary>
    /// The step of the attack we are currently in.
    /// </summary>
    public AttackStep Step { get; set; } = step;

    /// <summary>
    /// The number of security checks performed in the current battle.
    /// </summary>
    public int SecurityCheckCount { get; set; }

    /// <summary>
    /// The current card revealed for the security check.
    /// </summary>
    public GameCardId? CurrentSecurityCheck { get; set; }

    public (GameCharacterId Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step) Deconstruct()
    {
        return (Attacker, Target, TargetPlayer, Step);
    }
}