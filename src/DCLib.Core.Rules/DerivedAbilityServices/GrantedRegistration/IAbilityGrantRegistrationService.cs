namespace DCLib.Core.Rules.DerivedAbilityServices.GrantedRegistration;

using AbilityStateServices.AppliedEffect;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Data.Types;

/// <summary>
/// A service for registering authored abilities and resolving their source properties.
/// It stores effective source details for authored abilities at registration time.
/// </summary>
/// <remarks>
/// The service only handles the registration wrapping around activated-type abilities, and does not handle the grant registration of continuous abilities.
/// This is because continuous abilities' state is continuously updated and uses the source card's current state, rather than the state at
/// the point in time of registration. Continuous abilities are handled by the <see cref="AppliedEffectService" />.
/// </remarks>
internal interface IAbilityGrantRegistrationService
{
    /// <summary>
    /// Gets the source card types for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The card types from the source (card or character), or CardTypes.Unknown for player/unknown sources.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public CardTypes GetSourceCardTypes(AbilityId abilityId);

    /// <summary>
    /// Gets the source colour for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The colour from the source (card or character), or Colour.Unknown for player/unknown sources.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public Colour GetSourceColour(AbilityId abilityId);

    /// <summary>
    /// Gets the source level for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The level from the source (card or character), or null if there is no level.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public int? GetSourceLevel(AbilityId abilityId);

    /// <summary>
    /// Gets the source DP (Digimon Power) for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The DP from the source (card or character), or null if there is no DP.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public int? GetSourceDp(AbilityId abilityId);

    /// <summary>
    /// Gets the source names for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>A set of card names from the source (card or character), or empty set for player/unknown sources.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public HashSet<int> GetSourceNames(AbilityId abilityId);

    /// <summary>
    /// Gets the source traits for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>A set of traits from the source (card or character), or empty set for player/unknown sources.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public HashSet<Trait> GetSourceTraits(AbilityId abilityId);

    /// <summary>
    /// Gets the source archetypes for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>A set of archetypes from the source (card or character), or empty set for player/unknown sources.</returns>
    /// <remarks>
    /// Uses stored registration details when available; abilities registered directly by effect-state services resolve live.
    /// </remarks>
    public HashSet<Archetype> GetSourceArchetypes(AbilityId abilityId);

    /// <summary>
    /// Registers the ability with all source details at the point in time of registration, and assigns it to the given handler.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to register.</param>
    /// <param name="handler">The handler to assign the ability to.</param>
    /// <returns>If an ability was registered.</returns>
    public bool RegisterAbility(AbilityId abilityId, AbilityHandler handler);
}