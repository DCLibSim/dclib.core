namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Types;

/// <summary>
/// A service used for performing publicly available actions to an ability.
/// </summary>
public interface IAbilityService
{
    /// <summary>
    /// Activates the specified ability and performs all operations.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability to activate.</param>
    /// <returns>True if the ability was successfully activated, false otherwise.</returns>
    public bool ActivateAbility(AbilityId abilityId);

    /// <summary>
    /// Retrieves the description string for the specified ability for display purposes.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The string identifier for the ability's description, or null if not found.</returns>
    public StringIdentifier? GetAbilityDescription(AbilityId abilityId);

    /// <summary>
    /// Gets the identifier of the ability currently being activated, if any.
    /// </summary>
    /// <returns>The ability ID currently activating, or null if none.</returns>
    public AbilityId? GetCurrentActivatingAbility();

    /// <summary>
    /// Retrieves the card that is handling the specified ability's effects.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The game card ID of the handler, or null if not applicable.</returns>
    public GameCardId? GetHandlerCard(AbilityId abilityId);

    /// <summary>
    /// Retrieves the player who is handling the specified ability's effects.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The player handling the ability.</returns>
    public Player GetHandlerPlayer(AbilityId abilityId);

    /// <summary>
    /// Retrieves the original source card that initiated the chain of abilities.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The game card ID of the original source, or null if not found.</returns>
    public GameCardId? GetOriginalSourceCard(AbilityId abilityId);

    /// <summary>
    /// Retrieves the source card that directly triggered the ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The game card ID of the source, or null if not found.</returns>
    public GameCardId? GetSourceCard(AbilityId abilityId);
}