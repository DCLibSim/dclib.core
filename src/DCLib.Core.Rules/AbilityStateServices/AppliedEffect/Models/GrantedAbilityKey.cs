namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect.Models;

using Abstractions.Models;

/// <summary>
/// A key for tracking how a granted/copied ability was registered from what circumstances.
/// </summary>
/// <param name="CharacterRegisteredTo">The character we are registering to.</param>
/// <param name="CopyingAbility">The ability we are copying.</param>
/// <param name="SourceAbility">The original instance of the ability.</param>
internal record struct GrantedAbilityKey(GameCharacterId CharacterRegisteredTo, AbilityId CopyingAbility, AbilityId SourceAbility);