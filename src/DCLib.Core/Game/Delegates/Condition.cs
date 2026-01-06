namespace DCLib.Core.Game.Delegates;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using Types;

/// <summary>
/// A delegate provided to lua for checking if an ability is triggered or active.
/// </summary>
/// <param name="ability">The ability that this condition belongs to.</param>
/// <param name="user">The player that the ability belongs to.</param>
/// <param name="targetCards">The cards that are affected the event.</param>
/// <param name="targetInstaces">The instances that are affected by the event.</param>
/// <param name="targetPlayer">The player that was affected by the event.</param>
/// <param name="triggerEvent">The event that triggered this ability.</param>
/// <param name="reasonAbility">The ability that triggered this ability, if it exists.</param>
/// <param name="reasonPlayer">The player that owned the ability that triggered this ability.</param>
/// <returns>If the ability is allowed to be triggered.</returns>
internal delegate bool ConditionFunc(
    AbilityId ability,
    Player user,
    IEnumerable<GameCardId> targetCards,
    IEnumerable<GameInstanceId> targetInstaces,
    Player? targetPlayer,
    TriggerEvent? triggerEvent,
    AbilityId? reasonAbility,
    Player? reasonPlayer);