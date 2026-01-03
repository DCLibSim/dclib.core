namespace DCLib.Core.Game.Delegates;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;

/// <summary>
/// A method that is called and impacts the game.
/// </summary>
/// <param name="ability">The ability that this operation is attached to.</param>
/// <param name="user">The player that is activating this ability.</param>
/// <param name="targets">The targets affected by the event that triggered this ability.</param>
/// <param name="targetPlayer">The player targeted by the event that triggered this ability.</param>
/// <param name="reasonAbility">The ability that triggered this ability.</param>
/// <param name="reasonPlayer">The player that owned the ability that triggered this ability.</param>
internal delegate void OperationFunc(
    Ability ability,
    Player user,
    IEnumerable<GameCard> targets,
    Player? targetPlayer,
    Ability? reasonAbility,
    Player? reasonPlayer);