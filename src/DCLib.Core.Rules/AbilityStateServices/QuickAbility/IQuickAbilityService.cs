namespace DCLib.Core.Rules.AbilityStateServices.QuickAbility;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

/// <summary>
/// Finds the abilities that can be quick-activated in response to an event
/// (counter and security abilities). Read-only: it only reports which abilities are eligible and never activates them.
/// </summary>
internal interface IQuickAbilityService
{
    /// <summary>
    /// Gets the counter abilities that the defending player may activate in response to an event.
    /// </summary>
    /// <param name="defendingPlayer">The player who controls the counter abilities, normally the defender of the attack.</param>
    /// <param name="eventProperties">The properties of the event being responded to, used to evaluate each ability's condition.</param>
    /// <returns>
    /// The registered counter abilities whose handler is in the correct location, is controlled by
    /// <paramref name="defendingPlayer"/>, and whose condition is satisfied by <paramref name="eventProperties"/>.
    /// Empty if none are eligible.
    /// </returns>
    public IEnumerable<RegisteredAbility> GetCounterAbilities(Player defendingPlayer, EventProperties eventProperties);

    /// <summary>
    /// Gets the security abilities of a card that has been revealed from security.
    /// </summary>
    /// <param name="gameCardId">The revealed security card. Only abilities handled by this card are returned.</param>
    /// <param name="eventProperties">The properties of the event being responded to, used to evaluate each ability's condition.</param>
    /// <returns>
    /// The registered security abilities handled by <paramref name="gameCardId"/> whose condition is satisfied by
    /// <paramref name="eventProperties"/>. Empty if none are eligible. Unlike counter abilities, the handler's location is not checked,
    /// because the card is in security when it is revealed.
    /// </returns>
    public IEnumerable<RegisteredAbility> GetSecurityAbilitiesForCard(GameCardId gameCardId, EventProperties eventProperties);
}