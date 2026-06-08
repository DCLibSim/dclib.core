namespace DCLib.Core.Rules.Repositories.GameStateRepository.Models;

using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;

/// <summary>
/// Game State properties of an attack.
/// </summary>
/// <param name="Attacker">The character making the attack.</param>
/// <param name="Target">The character the attack was made against.</param>
/// <param name="TargetPlayer">If the attack is targeted at a player instead of the character.</param>
/// <param name="Step">The step of the attack we are currently in.</param>
internal sealed class AttackState(GameCharacterId Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step)
{
    /// <summary>The character making the attack.</summary>
    public GameCharacterId Attacker { get; init; } = Attacker;

    /// <summary>The character the attack was made against.</summary>
    public GameCharacterId? Target { get; init; } = Target;

    /// <summary>If the attack is targeted at a player instead of the character.</summary>
    public Player? TargetPlayer { get; init; } = TargetPlayer;

    /// <summary>The step of the attack we are currently in.</summary>
    public AttackStep Step { get; set; } = Step;

    public (GameCharacterId Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step) Deconstruct()
    {
        return (Attacker, Target, TargetPlayer, Step);
    }
}