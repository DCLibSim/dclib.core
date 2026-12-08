namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect.Models;

using Abstractions.Models;

/// <summary>
/// A key for tracking how a granted/copied ability was registered from what circumstances.
/// </summary>
/// <param name="CharacterRegisteredTo">The character we are registering to.</param>
/// <param name="CopyingAbility">The ability we are copying.</param>
/// <param name="SourceAbility">The original instance of the ability.</param>
/// <param name="CopyIndex">The zero-based index of the copy, when the same ability is granted to the character more than once.</param>
/// <remarks>
/// Currently, to reduce the attack surface of copied abilities, we've targeted only characters as the available target <paramref name="CharacterRegisteredTo"/>.
/// As, Duplicating Abilities will only work on Characters. However, Granting Abilities may require other targets.
/// </remarks>
internal record struct GrantedAbilityKey(GameCharacterId CharacterRegisteredTo, AbilityId CopyingAbility, AbilityId SourceAbility, int CopyIndex = 0);