namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

/// <summary>
/// Provides services for managing the lifecycle and application of continuous abilities.
/// Tracks which continuous abilities are active, queries applied effects on game entities,
/// and updates the active ability state when game state changes occur.
/// </summary>
internal interface IAppliedEffectService
{
    /// <summary>
    /// Checks if any applied effect's value satisfies a particular condition.
    /// Used for applied effects where any single applied effect would prevent something.
    /// </summary>
    /// <param name="cardId">The card to check for applied effects against.</param>
    /// <param name="appliedEffects">The applied effect types to check against.</param>
    /// <param name="targetCard">The card this value is targeting.</param>
    /// <param name="targetCharacter">The character this value is targeting.</param>
    /// <param name="targetPlayer">The player this value is targeting.</param>
    /// <param name="targetAbility">The ability this value is targeting.</param>
    /// <param name="targetReason">The reason this value is targeting.</param>
    /// <returns>If any applied effect satisfies this condition for the card.</returns>
    public bool ExistsAppliedEffectFor(GameCardId cardId,
        AppliedEffect[] appliedEffects,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason);

    /// <summary>
    /// Checks if any applied effect's value satisfies a particular condition.
    /// Used for applied effects where any single applied effect would prevent something.
    /// </summary>
    /// <param name="characterId">The character to check for applied effects against.</param>
    /// <param name="appliedEffects">The applied effect types to check against.</param>
    /// <param name="targetCard">The card this value is targeting.</param>
    /// <param name="targetCharacter">The character this value is targeting.</param>
    /// <param name="targetPlayer">The player this value is targeting.</param>
    /// <param name="targetAbility">The ability this value is targeting.</param>
    /// <param name="targetReason">The reason this value is targeting.</param>
    /// <returns>If any applied effect satisfies this condition for the character.</returns>
    public bool ExistsAppliedEffectFor(GameCharacterId characterId,
        AppliedEffect[] appliedEffects,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason);

    /// <summary>
    /// Checks if any applied effect's value satisfies a particular condition.
    /// Used for applied effects where any single applied effect would prevent something.
    /// </summary>
    /// <param name="player">The player to check for applied effects against.</param>
    /// <param name="appliedEffects">The applied effect types to check against.</param>
    /// <param name="targetCard">The card this value is targeting.</param>
    /// <param name="targetCharacter">The character this value is targeting.</param>
    /// <param name="targetPlayer">The player this value is targeting.</param>
    /// <param name="targetAbility">The ability this value is targeting.</param>
    /// <param name="targetReason">The reason this value is targeting.</param>
    /// <returns>If any applied effect satisfies this condition for the player.</returns>
    public bool ExistsAppliedEffectFor(Player player,
        AppliedEffect[] appliedEffects,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason);
    
    /// <summary>
    /// Gets all currently active continuous abilities.
    /// </summary>
    /// <returns>A set of abilities that were set up as active during the last continuous check.</returns>
    public IEnumerable<RegisteredAbility> GetActiveContinuousAbilities();

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified card.
    /// </summary>
    /// <param name="card">The card to query applied effects for.</param>
    /// <param name="appliedEffects">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the card (ordered oldest to newest).</returns>
    public IEnumerable<RegisteredAbility> GetAppliedEffectsFor(GameCardId card, params AppliedEffect[] appliedEffects);

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified character.
    /// </summary>
    /// <param name="character">The character to query applied effects for.</param>
    /// <param name="appliedEffects">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the character (ordered oldest to newest).</returns>
    public IEnumerable<RegisteredAbility> GetAppliedEffectsFor(GameCharacterId character, params AppliedEffect[] appliedEffects);

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified player.
    /// </summary>
    /// <param name="player">The player to query applied effects for.</param>
    /// <param name="appliedEffects">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the player (ordered oldest to newest).</returns>
    public IEnumerable<RegisteredAbility> GetAppliedEffectsFor(Player player, params AppliedEffect[] appliedEffects);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified card.
    /// Used for applied effects where the value is meant to overwrite another value.
    /// </summary>
    /// <param name="card">The card to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsFor(GameCardId card, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified character.
    /// Used for applied effects where the value is meant to overwrite another value.
    /// </summary>
    /// <param name="character">The character to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsFor(GameCharacterId character, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type affecting the specified player.
    /// Used for applied effects where the value is meant to overwrite another value.
    /// </summary>
    /// <param name="player">The player to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsFor(Player player, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the evaluated value from an ability's <see cref="Ability.Value"/> function. Allows caching of an already evaluated ability.
    /// </summary>
    /// <param name="ability">The ability to evaluate the value for.</param>
    /// <param name="targetCard">The card being targeted for the value evaluation.</param>
    /// <param name="targetCharacter">The character being targeted for the value evaluation.</param>
    /// <param name="targetPlayer">The player being targeted for the value evaluation.</param>
    /// <param name="targetAbility">The ability being targeted for the value evaluation.</param>
    /// <param name="targetReason">The reason the ability is being resolved.</param>
    /// <returns>The integer value cached or resolved from the execution.</returns>
    public int? GetAbilityValue(RegisteredAbility ability,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason);
    
    /// <summary>
    /// Checks if a continuous ability is currently active as part of the card.
    /// </summary>
    /// <param name="ability">The registered continuous ability to check.</param>
    /// <param name="eventProperties">The properties of the most recent event.</param>
    /// <returns>If the registered continuous ability is active.</returns>
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null);
}