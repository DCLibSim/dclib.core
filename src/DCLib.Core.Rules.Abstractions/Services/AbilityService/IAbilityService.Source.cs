namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Data.Types;

/// <summary>
/// A partial interface for manipulating an Ability's source properties.
/// This file contains all methods for retrieving information about the source (card or character) of an ability.
/// </summary>
public partial interface IAbilityService
{
    /// <summary>
    /// Gets the source archetypes for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>A set of archetypes from the source (card or character), or empty set for player/unknown sources.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public HashSet<Archetype> GetSourceArchetypes(AbilityId abilityId);

    /// <summary>
    /// Gets the source card types for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The card types from the source (card or character), or CardTypes.Unknown for player/unknown sources.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public CardTypes GetSourceCardTypes(AbilityId abilityId);

    /// <summary>
    /// Gets the source colour for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The colour from the source (card or character), or Colour.Unknown for player/unknown sources.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public Colour GetSourceColour(AbilityId abilityId);

    /// <summary>
    /// Gets the source DP (Defence Points) for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The DP from the source (card or character), or null if it has no DP.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public int? GetSourceDp(AbilityId abilityId);

    /// <summary>
    /// Gets the source level for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>The level from the source (card or character), or null if no level is available.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public int? GetSourceLevel(AbilityId abilityId);

    /// <summary>
    /// Gets the source names for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>A set of card names from the source (card or character), or empty set for player/unknown sources.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public HashSet<int> GetSourceNames(AbilityId abilityId);

    /// <summary>
    /// Gets the source traits for an ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to get source details for.</param>
    /// <returns>A set of traits from the source (card or character), or empty set for player/unknown sources.</returns>
    /// <remarks>
    /// Uses cached details if the ability is registered and has the granted modifier.
    /// Otherwise, resolves live via GetSourceHandler.Match pattern.
    /// </remarks>
    public HashSet<Trait> GetSourceTraits(AbilityId abilityId);
}