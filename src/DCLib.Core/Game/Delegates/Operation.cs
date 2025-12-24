namespace DCLib.Core.Game.Delegates;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Models;

/// <summary>
/// A method that is called and impacts the game.
/// </summary>
/// <param name="ability"></param>
/// <param name="user"></param>
/// <param name="targets"></param>
/// <param name="targetPlayer"></param>
/// <param name="triggerEvent"></param>
/// <param name="reasonAbility"></param>
/// <param name="reasonPlayer"></param>
internal delegate void OperationFunc(
    Ability ability,
    Player user,
    IEnumerable<GameCard> targets,
    Player? targetPlayer,
    TriggerEvent? triggerEvent,
    Ability? reasonAbility,
    Player? reasonPlayer);