namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;

internal interface IAbilityService
{
    /// <summary>
    /// Adds an ability to the ability service for it to track.
    /// </summary>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability);

    /// <summary>
    /// Gets the abilities that have triggered based on the provided parameters.
    /// </summary>
    /// <param name="triggerEvent">The event that occurred.</param>
    /// <param name="targets">The cards that the event affected.</param>
    /// <param name="targetPlayer">The player that the event affected.</param>
    /// <param name="reasonAbility">The ability that caused this event.</param>
    /// <param name="reasonPlayer">The player that caused this event.</param>
    /// <returns>A list of abilities that were triggered.</returns>
    public IEnumerable<Ability> GetTriggeredAbilities(TriggerEvent triggerEvent, IEnumerable<GameCard> targets, Player targetPlayer, Ability? reasonAbility, Player? reasonPlayer);
}
