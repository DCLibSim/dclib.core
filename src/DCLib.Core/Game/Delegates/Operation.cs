namespace DCLib.Core.Game.Delegates;

using DCLib.Core.Data.Types;

public delegate void OperationFunc(
    Ability ability,
    Player user,
    IEnumerable<GameCard> targets,
    Player? targetPlayer,
    TriggerEvent? triggerEvent,
    Ability? reasonAbility,
    Player? reasonPlayer);