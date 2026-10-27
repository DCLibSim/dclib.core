namespace DCLib.Core.Rules.AbilityStateServices.ManualAbility;

using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

internal interface IManualAbilityService
{
    /// <summary>
    /// Gets all the manual ignition abilities a turn player can activate
    /// in an open game state.
    /// </summary>
    /// <param name="turnPlayer">The current player whose turn it is.</param>
    /// <returns>A list of abilities that can be activated by the player.</returns>
    public IEnumerable<RegisteredAbility> GetActiveManualAbilities(Player turnPlayer);

    public bool IsActive(RegisteredAbility ability);
}