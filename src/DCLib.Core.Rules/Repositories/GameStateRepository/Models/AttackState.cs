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
internal sealed record AttackState(GameCharacterId Attacker, GameCharacterId? Target, Player? TargetPlayer, AttackStep Step);