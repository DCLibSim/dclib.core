namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Models;
using Types;

/// <summary>
/// A public API for manipulating an Ability's game state information.
/// </summary>
public partial interface IAbilityService
{
    /// <summary>
    /// Gets the timing an ability is categorised under (for example When Attacking).
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's timing, or <see cref="Timing.None"/> if it has none.</returns>
    /// <remarks>A timing is a categorical marker only. The engine uses it for no rules.</remarks>
    public Timing GetTiming(AbilityId abilityId);

    /// <summary>
    /// Sets the timing an ability is categorised under. An ability has at most one timing.
    /// </summary>
    /// <param name="abilityId">The ability to change.</param>
    /// <param name="timing">The timing. A value the engine does not name is a custom timing, and is stored as it is.</param>
    public void SetTiming(AbilityId abilityId, Timing timing);

    /// <summary>
    /// Checks whether an ability has the given timing.
    /// </summary>
    /// <param name="abilityId">The ability to check.</param>
    /// <param name="timing">The timing. <see cref="Timing.None"/> never matches.</param>
    /// <returns><see langword="true"/> if the ability has exactly that timing; otherwise <see langword="false"/>.</returns>
    public bool HasTiming(AbilityId abilityId, Timing timing);

    /// <summary>
    /// Gets the abilities of a handler (a character or a card) that have the given timing, including abilities from its other cards.
    /// </summary>
    /// <param name="handler">The handler to look at: a character (which includes abilities from its other cards) or a card.</param>
    /// <param name="timing">The timing. <see cref="Timing.None"/> matches nothing.</param>
    /// <returns>The matching abilities.</returns>
    public IReadOnlyList<AbilityId> GetAbilitiesForHandlerWithTiming(AbilityHandler handler, Timing timing);
}
