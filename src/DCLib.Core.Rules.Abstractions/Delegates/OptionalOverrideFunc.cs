namespace DCLib.Core.Rules.Abstractions.Delegates;

using Models;
using Types;

/// <summary>
/// A method that is called to evaluate if an optional ability should be treated as mandatory instead.
/// Used specifically by abilities that reduce memory costs, and were required for the legality pre-check of digivolving/playing a card.
/// </summary>
public delegate bool OptionalOverrideFunc(
    AbilityId self,
    GameCardId? targetCard,
    GameCharacterId? targetCharacter,
    Player? targetPlayer,
    AbilityId? targetAbility);