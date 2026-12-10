namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Models;
using Types;

/// <summary>
/// A partial interface for reading and writing an ability's own properties.
/// This file holds the getters (and the setters that had no counterpart) for every property of an <see cref="Ability"/>
/// that is not a delegate and not a categorical marker covered elsewhere (keywords and timings).
/// </summary>
public partial interface IAbilityService
{
    /// <summary>
    /// Gets the ability type of an ability.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's type, or <see cref="AbilityType.Unknown"/> if it has not been set.</returns>
    public AbilityType GetAbilityType(AbilityId abilityId);

    /// <summary>
    /// Gets the activation count limit of an ability.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The activation count limit, or <see langword="null"/> if the ability has no limit.</returns>
    public ActivationCountLimit? GetActivationLimit(AbilityId abilityId);

    /// <summary>
    /// Gets the string identifier used to describe the ability in an ability selection screen.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's description, or <see langword="null"/> if it has none.</returns>
    public StringIdentifier? GetDescription(AbilityId abilityId);

    /// <summary>
    /// Gets the applied effect that a continuous ability produces.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's applied effect, or <see cref="AppliedEffect.None"/> if it has none.</returns>
    public AppliedEffect GetEffect(AbilityId abilityId);

    /// <summary>
    /// Gets the effect icons of an ability (for example Once Per Turn).
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's effect icon flags.</returns>
    /// <remarks>An effect icon is a categorical marker only. The engine uses it for no rules.</remarks>
    public EffectIcon GetEffectIcon(AbilityId abilityId);

    /// <summary>
    /// Gets the event the ability reacts to.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's event, or <see cref="TriggerEvent.None"/> if it has none.</returns>
    public TriggerEvent GetEvent(AbilityId abilityId);

    /// <summary>
    /// Gets the label of an ability: a value the script keeps track of. The engine never interprets it.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's label, or 0 if it has not been set.</returns>
    public int GetLabel(AbilityId abilityId);

    /// <summary>
    /// Gets the location the ability's handler must be in for the ability to be active.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's location flags.</returns>
    public Location GetLocation(AbilityId abilityId);

    /// <summary>
    /// Gets the original source of an ability: the card whose text started the chain of abilities that created it.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The card that is the original source of the ability.</returns>
    public GameCardId GetOriginalSource(AbilityId abilityId);

    /// <summary>
    /// Gets the special properties of an ability (for example whether it is an effect, an ability or a rule).
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's property flags.</returns>
    public AbilityProperty GetProperties(AbilityId abilityId);

    /// <summary>
    /// Gets the reason modifier of an ability, which is the reason attached to the effects the ability causes.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's reason modifier.</returns>
    public Reason GetReasonModifier(AbilityId abilityId);

    /// <summary>
    /// Gets the reset information of an ability: the event that removes it from the game, and how many times that event occurs first.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's reset information.</returns>
    public ResetInformation GetResetInformation(AbilityId abilityId);

    /// <summary>
    /// Gets the source of an ability: the card, character or player whose text is creating it.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's source.</returns>
    public AbilityHandler GetSource(AbilityId abilityId);

    /// <summary>
    /// Gets the locations in which the ability looks for target candidates.
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The locations on the handler's player's side, and on the opponent's side.</returns>
    public (Location Owner, Location Opponent) GetTargetLocation(AbilityId abilityId);

    /// <summary>
    /// Sets the activation count limit of an ability.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="activationLimit">The activation count limit, or <see langword="null"/> to remove the limit.</param>
    public void SetActivationLimit(AbilityId abilityId, ActivationCountLimit? activationLimit);

    /// <summary>
    /// Sets the string identifier used to describe the ability in an ability selection screen.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="description">The description, or <see langword="null"/> to remove it.</param>
    public void SetDescription(AbilityId abilityId, StringIdentifier? description);

    /// <summary>
    /// Sets the effect icons of an ability.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="effectIcon">The effect icon flags. Bits the engine does not name are stored as they are.</param>
    public void SetEffectIcon(AbilityId abilityId, EffectIcon effectIcon);

    /// <summary>
    /// Sets the label of an ability: a value the script keeps track of. The engine never interprets it.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="label">The label.</param>
    public void SetLabel(AbilityId abilityId, int label);

    /// <summary>
    /// Sets the special properties of an ability.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="properties">The property flags.</param>
    public void SetProperties(AbilityId abilityId, AbilityProperty properties);
}
