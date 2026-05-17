namespace DCLib.Core.Rules.Abstractions.Delegates;

using Models;
using Types;

/// <summary>
/// A method that is called to evaluate if a continuous ability applies to a specific card, character, or ability.
/// </summary>
/// <param name="self">The ability itself that is being evaluated.</param>
/// <param name="targetCard">The card to check if the continuous ability should apply to.</param>
/// <param name="targetCharacter">The character to check if the continuous ability should apply to.</param>
/// <param name="targetPlayer">The player to check if the continuous ability should apply to said player.</param>
/// <param name="targetAbility">An ability to check if the current ability should apply said other ability.</param>
public delegate bool ContinuousTargetFunc(
    AbilityId self,
    GameCardId? targetCard,
    GameCharacterId? targetCharacter,
    Player? targetPlayer,
    AbilityId? targetAbility);