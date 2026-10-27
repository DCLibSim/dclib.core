namespace DCLib.Core.Rules.BaseQueryServices.Abilities;

using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.EffectFlagRepository.Models;

internal interface IQueryAbilityService
{
    /// <summary>
    /// Checks that the activation count limit for an ability has been reached.
    /// </summary>
    /// <param name="ability">The ability that has the activation count limit.</param>
    /// <returns>If the activation count limit has been reached.</returns>
    public bool CheckActivationCountLimit(RegisteredAbility ability);
    
    /// <summary>
    /// Gets all the abilities assigned to a handler, should be run after refreshing the applied effect service.
    /// </summary>
    /// <param name="handler">The handler to check against.</param>
    /// <returns>A list of abilities registered to the handler, including character abilities.</returns>
    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToHandler(AbilityHandler handler);
    
    /// <summary>
    /// An internal method, used for grabbing the ability activation count information for a registered ability.
    /// </summary>
    /// <param name="ability">The ability to get the reset information for.</param>
    /// <returns>The handler group or global group that it's attached to, the number of times the ability can be activated, and when the activation gets reset.</returns>
    public (HandlerEffectGroup? HandlerGroup, GlobalEffectGroup? GlobalGroup, int Count, ResetEvent ResetEvent) GetAbilityActivationCountInformation(RegisteredAbility ability);
    
    /// <summary>
    /// Gets the actual handler of the ability, which isn't obfuscated by the ability type modifier.
    /// </summary>
    /// <param name="ability">The ability that has already been registered to the repository.</param>
    /// <returns>The actual handler of the ability with modifications applied based on the ability type modifier.</returns>
    public AbilityHandler GetHandler(RegisteredAbility ability);
    
    /// <summary>
    /// Gets the handler player of the ability, which is the player that is currently controlling the ability.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>The player that owns the ability.</returns>
    public Player GetHandlerPlayer(RegisteredAbility ability);
    
    /// <summary>
    /// Gets the reason player of the ability, which is the player that is currently controlling the reason ability.
    /// </summary>
    /// <param name="eventProperties">The event properties, that includes a reason ability.</param>
    /// <returns>The player that owns the reason ability.</returns>
    public Player? GetReasonPlayer(EventProperties eventProperties);
    
    /// <summary>
    /// Checks if the handler of the ability is in the correct location to activate the ability.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>If the handler of the ability is in the correct location.</returns>
    public bool IsHandlerInLocation(RegisteredAbility ability);
    
    /// <summary>
    /// Checks if the ability's condition is satisfied.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <param name="eventProperties">A set of event properties for an event that has just occurred.</param>
    /// <returns>If the ability satisfies its conditions.</returns>
    public bool IsSatisfyCondition(RegisteredAbility ability, EventProperties? eventProperties = null);
}