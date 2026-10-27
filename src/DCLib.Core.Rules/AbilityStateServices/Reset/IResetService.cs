namespace DCLib.Core.Rules.AbilityStateServices.Reset;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Resets all abilities, effect flags, and activation counts upon reaching a reset event.
/// </summary>
internal interface IResetService
{
    /// <summary>
    /// Performs a reset for all flags with the specific <paramref name="resetEvent"/>.
    /// </summary>
    /// <param name="resetEvent">The event that has occurred to reset the flags.</param>
    public void ResetAllForEvent(ResetEvent resetEvent);
    
    /// <summary>
    /// Performs a reset for all flags attached to a specific card(s).
    /// </summary>
    /// <param name="cards">A list of all cards to reset for.</param>
    /// <param name="resetEvent">The event that has occurred to reset the flags.</param>
    public void ResetEventForCards(IEnumerable<GameCardId> cards, ResetEvent resetEvent);
    
    /// <summary>
    /// Performs a reset for all flags attached to a specific character(s).
    /// </summary>
    /// <param name="characters">A list of all characters to reset for.</param>
    /// <param name="resetEvent">The event that has occurred to reset the flags.</param>
    public void ResetEventForCharacters(IEnumerable<GameCharacterId> characters, ResetEvent resetEvent);
}