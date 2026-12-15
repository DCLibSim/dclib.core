namespace DCLib.Core.Rules.DerivedAbilityServices.Activate;

using DCLib.Core.Rules.Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

internal interface IAbilityActivateService
{
    /// <summary>
    /// Attempts to activate a single ability by running its <c>Operation</c>.
    /// Checks <see cref="CanActivateAbility"/> first, so the same legality rules apply
    /// (applied effects, registration, handler location, activation limits and the activation condition).
    /// </summary>
    /// <param name="ability">The ability to activate.</param>
    /// <param name="properties">Event properties (targets, trigger event, reason) to pass into the ability, if any.</param>
    /// <param name="cancellationToken">Token used to cancel the player's choice.</param>
    /// <returns>
    /// <c>true</c> if the ability's <c>Operation</c> was run; <c>false</c> if the ability could not be
    /// activated or has no <c>Operation</c>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">The ability's type cannot be activated.</exception>
    public Task<bool> ActivateAbility(RegisteredAbility ability, EventProperties? properties = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to activate all abilities in the list in any order.
    /// </summary>
    /// <param name="player">The player choosing the order.</param>
    /// <param name="abilitiesToActivate">The abilities to try activating, the same ability may be passed in multiple times.</param>
    /// <param name="eventProperties">Event properties to pass into the event.</param>
    /// <param name="cancellationToken">Token used to cancel the player's choice.</param>
    /// <returns>The number of abilities that were actually activated. Abilities that fail activation still count as handled but are not counted here.</returns>
    /// <exception cref="InvalidGameOperationException">
    /// The list is empty, or contains an ability whose type cannot be activated.
    /// </exception>
    public Task<int> ActivateAbilities(Player player, IEnumerable<RegisteredAbility> abilitiesToActivate, EventProperties? eventProperties, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to choose exactly one ability from the list, and attempts to activate it.
    /// The other abilities are not activated.
    /// </summary>
    /// <param name="player">The player choosing the ability.</param>
    /// <param name="abilitiesToActivate">The abilities the player can choose between.</param>
    /// <param name="eventProperties">Event properties to pass into the chosen ability.</param>
    /// <param name="cancellable">If <c>true</c>, the player may decline to choose any ability.</param>
    /// <param name="cancellationToken">Token used to cancel the player's choice.</param>
    /// <returns>
    /// <c>true</c> if the player chose an ability; <c>false</c> if the player cancelled.
    /// This does not report whether the chosen ability's activation succeeded.
    /// </returns>
    /// <exception cref="InvalidGameOperationException">
    /// The list is empty, or contains an ability whose type cannot be activated.
    /// </exception>
    public Task<bool> ActivateSingleAbilityFromOptions(Player player,
        IEnumerable<RegisteredAbility> abilitiesToActivate,
        EventProperties? eventProperties,
        bool cancellable = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether an ability can be activated right now. An ability can be activated when:
    /// <list type="bullet">
    /// <item><description>No <see cref="AppliedEffect.CannotActivate"/> effect applies to its handler's player or the handler itself.</description></item>
    /// <item><description>It is still registered (it has not been unregistered, for example by a copying ability).</description></item>
    /// <item><description>Its handler is in the ability's required location.</description></item>
    /// <item><description>Its global or per-handler activation count limit has not been reached.</description></item>
    /// <item><description>Its activation condition is satisfied.</description></item>
    /// <item><description>It has an <c>Operation</c> to run.</description></item>
    /// </list>
    /// The trigger condition is not checked, since direct activation skips it.
    /// <para>
    /// Note: despite the name, a passing check also records the activation in the global or handler
    /// activation count, so this method is not a side-effect-free query.
    /// </para>
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <param name="properties">Event properties (targets, trigger event, reason) passed to the activation condition, if any.</param>
    /// <returns><c>true</c> if the ability can be activated.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The ability's type cannot be activated.</exception>
    public bool CanActivateAbility(RegisteredAbility ability, EventProperties? properties = null);

    /// <summary>
    /// Gets the ability is currently being activated.
    /// </summary>
    /// <returns>The ability that is currently being activated, or no ability if no abilities are being activated.</returns>
    public RegisteredAbility? GetCurrentlyActivatingAbility();

    /// <summary>
    /// Gets the reason properties for an Event Property based on the currently activating ability.
    /// </summary>
    /// <returns>The ability that is activating, the player that activated it, and the whether it's a rule or effect.</returns>
    public (RegisteredAbility? reasonAbility, Player? reasonPlayer, Reason reason) GetExecutingReasonProperties();
    
    /// <summary>
    /// Checks if a specific ability is being activated at any point in the interruptive queue.
    /// </summary>
    /// <param name="abilityId">The ability that we want to check is being activated.</param>
    /// <returns>If the ability is being activated.</returns>
    public bool IsActivating(AbilityId abilityId);

    /// <summary>
    /// Sets a procedure as being performed within an ability's operation.
    /// </summary>
    /// <param name="procedure">The unique identifier of the procedure ability.</param>
    public void SetExecutingProcedure(AbilityId procedure);

    /// <summary>
    /// Sets a procedure that is not registered to an ability (such as attacking, or playing).
    /// All procedures set this way are considered rules.
    /// </summary>
    /// <param name="triggerEvent">The trigger event that a procedure would trigger, only used for classifying it.</param>
    /// <param name="performingPlayer">The player that performed this procedure.</param>
    public void SetExecutingProcedure(TriggerEvent triggerEvent, Player performingPlayer);

    /// <summary>
    /// Sets the last procedure that was set as executing as finished.
    /// </summary>
    public void SetProcedureAsFinished();
}