namespace DCLib.Core.Rules.Abstractions.Delegates;

using System.Threading.Tasks;
using Models;
using Types;

/// <summary>
/// A method that is called and impacts the game.
/// </summary>
/// <param name="ability">The ability that this operation is attached to.</param>
/// <param name="user">The player that is activating this ability.</param>
/// <param name="targetCards">The target cards affected by the event that triggered this ability.</param>
/// <param name="targetCharacters">The target characters affected by the event that triggered this ability.</param>
/// <param name="targetPlayer">The player targeted by the event that triggered this ability.</param>
/// <param name="reasonAbility">The ability that triggered this ability.</param>
/// <param name="reason">Why the event happened. <see cref="Reason.None"/> when there is no event.</param>
/// <param name="reasonPlayer">The player that owned the ability that triggered this ability.</param>
/// <returns>A task containing an integer value that may be used by the rules engine for checking continuation of specific rules actions.</returns>
public delegate Task<int> OperationFunc(
    AbilityId ability,
    Player user,
    IEnumerable<GameCardId> targetCards,
    IEnumerable<GameCharacterId> targetCharacters,
    Player? targetPlayer,
    AbilityId? reasonAbility,
    Reason reason,
    Player? reasonPlayer);
    
/// <summary>
/// A method that is called and impacts the game but does not return a value.
/// It will be mapped into a <see cref="OperationFunc"/>.
/// </summary>
/// <param name="ability">The ability that this operation is attached to.</param>
/// <param name="user">The player that is activating this ability.</param>
/// <param name="targetCards">The target cards affected by the event that triggered this ability.</param>
/// <param name="targetCharacters">The target characters affected by the event that triggered this ability.</param>
/// <param name="targetPlayer">The player targeted by the event that triggered this ability.</param>
/// <param name="reasonAbility">The ability that triggered this ability.</param>
/// <param name="reason">Why the event happened. <see cref="Reason.None"/> when there is no event.</param>
/// <param name="reasonPlayer">The player that owned the ability that triggered this ability.</param>
public delegate Task OperationAction(
    AbilityId ability,
    Player user,
    IEnumerable<GameCardId> targetCards,
    IEnumerable<GameCharacterId> targetCharacters,
    Player? targetPlayer,
    AbilityId? reasonAbility,
    Reason reason,
    Player? reasonPlayer);