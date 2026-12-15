namespace DCLib.Core.Rules.DerivedAbilityServices.GrantedRegistration.Models;

using DCLib.Core.Data.Types;

/// <summary>
/// The state of an ability's source card or character, as it was at the point in time of registration.
/// It does not change if the source changes later.
/// </summary>
/// <param name="CardType">The card type(s) of the source, including types added by applied effects.</param>
/// <param name="Colour">The colour(s) of the source.</param>
/// <param name="Level">The level of the source. Null when the source has no level.</param>
/// <param name="Dp">The DP of the source. Null when the source has no DP.</param>
/// <param name="Names">The card name ids of the source, including aliases.</param>
/// <param name="Traits">The traits of the source (printed values).</param>
/// <param name="Archetypes">The archetypes of the source (printed values).</param>
public sealed record AbilitySourceDetails(
    CardTypes CardType,
    Colour Colour,
    int? Level,
    int? Dp,
    IReadOnlyList<int> Names,
    IReadOnlySet<Trait> Traits,
    IReadOnlySet<Archetype> Archetypes);