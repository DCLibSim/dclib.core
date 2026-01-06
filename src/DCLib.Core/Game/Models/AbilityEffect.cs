namespace DCLib.Core.Game.Models;

using Data.Types;
using DCLib.Core.Game.Types;

/// <summary>
/// Tracks the continuous effects applied to a card.
/// </summary>
internal sealed class AbilityEffect
{
    /// <summary>
    /// The ability that is applying this effect.
    /// </summary>
    public AbilityId ReasonAbility { get; init; }

    /// <summary>
    /// The continuous effect being applied.
    /// </summary>
    public AppliedEffect AppliedEffect { get; init; }

    /// <summary>
    /// The value being applied.
    /// </summary>
    public int Value { get; init; }
}