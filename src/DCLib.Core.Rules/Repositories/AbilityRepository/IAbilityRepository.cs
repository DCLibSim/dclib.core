namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using DerivedAbilityServices.Activate.Models;
using DerivedAbilityServices.GrantedRegistration.Models;
using EffectFlagRepository.Models;
using GameStateChangeTracker;
using Rules.Models;

internal interface IAbilityRepository
{
    /// <summary>
    /// Adds an ability to the repository. If the ability has a handler, it is registered; otherwise, it is added as unregistered.
    /// </summary>
    /// <remarks>Generally it does not mutate game state until the ability is registered or reset.</remarks>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability);

    /// <summary>
    /// Checks the global activation count for the specified effect group.
    /// </summary>
    /// <param name="group">The global effect group to check.</param>
    /// <returns>The current activation count for the group.</returns>
    public int CheckGlobalActivationCount(GlobalEffectGroup group);

    /// <summary>
    /// Checks the handler activation count for the specified effect group.
    /// </summary>
    /// <param name="group">The handler effect group to check.</param>
    /// <returns>The current activation count for the group.</returns>
    public int CheckHandlerActivationCount(HandlerEffectGroup group);

    /// <summary>
    /// Creates a clone of an existing ability with a new unique identifier.
    /// The clone will have the same properties but a different AbilityId.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to clone.</param>
    /// <param name="newSource">The new source handler, if we need to overwrite the source handler.</param>
    /// <returns>The ID of the newly cloned ability.</returns>
    public AbilityId CloneAbility(AbilityId abilityId, AbilityHandler? newSource = null);

    /// <summary>
    /// A method for comparing the registration order of two different <see cref="AbilityType.Continuous"/> abilities.
    /// </summary>
    /// <param name="xAbilityIdentifier">The first ability to compare.</param>
    /// <param name="yAbilityIdentifier">The second ability to compare.</param>
    /// <returns></returns>
    public int CompareContinuousRegisteredOrder(AbilityId xAbilityIdentifier, AbilityId yAbilityIdentifier);

    /// <summary>
    /// Creates a new unregistered ability with the specified source and original source.
    /// The ability will have no handler and must be registered later.
    /// </summary>
    /// <param name="source">The source of the ability.</param>
    /// <param name="originalSource">The original source card that initiated the ability chain.</param>
    /// <returns>The ID of the newly created unregistered ability.</returns>
    public AbilityId CreateAbility(AbilityHandler source, GameCardId originalSource);

    /// <summary>
    /// Creates a new unregistered ability with the specified source.
    /// The source is used for both the source and original source.
    /// The ability will have no handler and must be registered later.
    /// </summary>
    /// <param name="source">The source card of the ability.</param>
    /// <returns>The ID of the newly created unregistered ability.</returns>
    public AbilityId CreateAbility(GameCardId source);

    /// <summary>
    /// Gets all abilities registered to a specific handler.
    /// </summary>
    /// <param name="handler">The handler to retrieve the abilities.</param>
    /// <param name="type"></param>
    /// <returns>A list of abilities that have been registered to a handler.</returns>
    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToOriginalHandler(AbilityHandler handler, AbilityType? type = null);

    /// <summary>
    /// Gets the ability by ID, whether registered or unregistered.
    /// </summary>
    /// <param name="abilityId">The ID of the ability.</param>
    /// <returns>The ability or null if not found.</returns>
    public Ability? GetAbilityById(AbilityId abilityId);

    /// <summary>
    /// Gets the ability type for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The ability type.</returns>
    public AbilityType GetAbilityType(AbilityId abilityId);

    /// <summary>
    /// Gets the ability type modifier for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The ability type modifier.</returns>
    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId);

    /// <summary>
    /// Gets the activation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The activation function.</returns>
    public ConditionFunc GetActivation(AbilityId abilityId);

    /// <summary>
    /// Gets the activation limit for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The activation limit, or null if not set.</returns>
    public ActivationCountLimit? GetActivationLimit(AbilityId abilityId);

    /// <summary>
    /// Gets the category effect icon for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The category effect icon value.</returns>
    public uint GetCategoryEffectIcon(AbilityId abilityId);

    /// <summary>
    /// Gets the category keyword ability for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The category keyword ability value.</returns>
    public uint GetCategoryKeywordAbility(AbilityId abilityId);

    /// <summary>
    /// Gets the category keyword effect for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The category keyword effect value.</returns>
    public uint GetCategoryKeywordEffect(AbilityId abilityId);

    /// <summary>
    /// Gets the category timing for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The category timing value.</returns>
    public uint GetCategoryTiming(AbilityId abilityId);

    /// <summary>
    /// Gets the ability that was most recently set to activating to determine which ability is currently activating.
    /// </summary>
    /// <returns>The ability identifier of the currently activating ability.</returns>
    public AbilityId? GetCurrentlyActivatingAbility();

    /// <summary>
    /// Gets the procedure that is currently being performed, if it is the most recent thing executing.
    /// </summary>
    /// <returns>
    /// The innermost procedure being performed, or <c>null</c> if none is, or if an ability activated inside it is still activating,
    /// as that ability is then the most recent context.
    /// </returns>
    public ExecutingProcedure? GetCurrentExecutingProcedure();

    /// <summary>
    /// Records that a procedure has started being performed. Every call must be paired with <see cref="PopExecutingProcedure"/>.
    /// </summary>
    /// <param name="ability">The procedure ability, or <c>null</c> for a procedure the rules perform that has no ability.</param>
    /// <param name="player">The player performing the procedure.</param>
    /// <param name="reason">The reason that actions taken while the procedure is performed are given.</param>
    /// <param name="triggerEvent">The event the procedure produces.</param>
    public void PushExecutingProcedure(AbilityId? ability, Player player, Reason reason, TriggerEvent triggerEvent);

    /// <summary>
    /// Records that the innermost procedure that was being performed has finished.
    /// </summary>
    /// <returns>If a procedure was being performed.</returns>
    public bool PopExecutingProcedure();

    /// <summary>
    /// Gets the integer label for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The ability label.</returns>
    public int GetLabel(AbilityId abilityId);

    /// <summary>
    /// Gets the related object label for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The related object: any identifier in the rules engine, or <see cref="LabelObject.None"/>.</returns>
    public LabelObject GetLabelObject(AbilityId abilityId);

    /// <summary>
    /// Gets the condition function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The condition function.</returns>
    public ConditionFunc GetCondition(AbilityId abilityId);

    /// <summary>
    /// Gets all continuous abilities in the repository.
    /// </summary>
    /// <returns>An enumerable of all continuous abilities.</returns>
    public IEnumerable<RegisteredAbility> GetContinuousAbilities();

    /// <summary>
    /// Gets all counter abilities in the repository.
    /// </summary>
    /// <returns>An enumerable of all counter abilities.</returns>
    public IEnumerable<RegisteredAbility> GetCounterAbiilities();

    /// <summary>
    /// Gets the description for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The description, or null if not set.</returns>
    public StringIdentifier? GetDescription(AbilityId abilityId);

    /// <summary>
    /// Gets the applied effect for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The applied effect.</returns>
    public AppliedEffect GetEffect(AbilityId abilityId);

    /// <summary>
    /// Gets the trigger event for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The trigger event.</returns>
    public TriggerEvent GetEvent(AbilityId abilityId);
    
    /// <summary>
    /// Gets all registered event hook abilities that listen to any of the trigger events.
    /// </summary>
    /// <param name="triggerEvents">The trigger events to match against.</param>
    /// <returns>A distinct list of event hooks that would trigger off any of the events.</returns>
    public IEnumerable<RegisteredAbility> GetEventHooksByEvent(params IEnumerable<TriggerEvent> triggerEvents);

    /// <summary>
    /// Gets the handler for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The handler, or null if not set.</returns>
    public AbilityHandler? GetHandler(AbilityId abilityId);

    /// <summary>
    /// Gets all immediate abilities that listen to any of the specified trigger events.
    /// </summary>
    /// <param name="triggerEvents">The trigger events to match against.</param>
    /// <returns>A distinct enumerable of all immediate abilities for the events.</returns>
    public IEnumerable<RegisteredAbility> GetImmediateAbilitiesByEvent(params IEnumerable<TriggerEvent> triggerEvents);

    /// <summary>
    /// Gets the active location for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The location in which the ability is active.</returns>
    public Location GetLocation(AbilityId abilityId);

    /// <summary>
    /// Gets all manual abilities in the repository.
    /// </summary>
    /// <returns>An enumerable of all manual abilities.</returns>
    public IEnumerable<RegisteredAbility> GetManualAbilities();

    /// <summary>
    /// Gets the operation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The operation function, or null if not set.</returns>
    public OperationFunc? GetOperation(AbilityId abilityId);

    /// <summary>
    /// Gets the original source card for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The original source card ID.</returns>
    public GameCardId GetOriginalSource(AbilityId abilityId);

    /// <summary>
    /// Gets the operational override function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The operational override function, or null if not set.</returns>
    public ConditionFunc? GetMandatoryWhen(AbilityId abilityId);

    /// <summary>
    /// Gets all procedure condition abilities in the repository.
    /// </summary>
    /// <returns>An enumerable of all procedure abilities.</returns>
    public IEnumerable<RegisteredAbility> GetProcedureAbilities();

    /// <summary>
    /// Gets the properties for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The ability properties.</returns>
    public AbilityProperty GetProperties(AbilityId abilityId);

    /// <summary>
    /// Gets the reason modifier for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The reason modifier attached to the effects the ability causes.</returns>
    public Reason GetReasonModifier(AbilityId abilityId);

    /// <summary>
    /// Gets the registered ability by ID.
    /// </summary>
    /// <param name="abilityId">The ID of the ability.</param>
    /// <returns>The registered ability or null if not found.</returns>
    public RegisteredAbility? GetRegisteredAbilityById(AbilityId abilityId);

    /// <summary>
    /// Gets the reset information for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The reset information.</returns>
    public ResetInformation GetResetInformation(AbilityId abilityId);

    /// <summary>
    /// Gets all security abilities.
    /// </summary>
    /// <returns>An enumerable of all security abilities in the repository.</returns>
    public IEnumerable<RegisteredAbility> GetSecurityAbilities();

    /// <summary>
    /// Gets the source handler for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The source handler.</returns>
    public AbilityHandler GetSource(AbilityId abilityId);
    
    /// <summary>
    /// Gets the source registration details for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The source registration details, or null if not set.</returns>
    public AbilitySourceDetails? GetSourceDetails(AbilityId abilityId);

    /// <summary>
    /// Gets the target function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The target function, or null if not set.</returns>
    public TargetFunc? GetTarget(AbilityId abilityId);
    
    /// <summary>
    /// Gets the locations that it affects for the owner of the effect and the opponent.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The zones that it affects for the owner, and the zones that it affects for the opponent.</returns>
    public (Location Owner, Location Opponent)? GetTargetLocation(AbilityId abilityId);

    /// <summary>
    /// Gets all triggered abilities that listen to any of the specified trigger events.
    /// </summary>
    /// <param name="triggerEvents">The trigger events to match against.</param>
    /// <returns>A distinct enumerable of all triggered abilities for the events.</returns>
    public IEnumerable<RegisteredAbility> GetTriggeredAbilitiesByEvent(params IEnumerable<TriggerEvent> triggerEvents);

    /// <summary>
    /// Gets the value function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The value function, or null if not set.</returns>
    public ValueFunc? GetValue(AbilityId abilityId);

    /// <summary>
    /// Checks if the specified ability is currently activating.
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <returns>If the ability is currently activating.</returns>
    public bool IsActivating(AbilityId ability);
    
    /// <summary>
    /// Checks if the specified ability is registered.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>True if the ability is registered; otherwise, false.</returns>
    public bool IsRegistered(AbilityId abilityId);

    /// <summary>
    /// Registers an existing ability with a handler, creating a RegisteredAbility.
    /// This method is used to assign a handler to an unregistered ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to register.</param>
    /// <param name="handler">The handler to assign to the ability.</param>
    /// <returns>The ID of the registered ability (same as input).</returns>
    [MutatesGameState]
    public AbilityId RegisterAbility(AbilityId abilityId, AbilityHandler handler);

    /// <summary>
    /// Registers the global activation count for the specified effect group.
    /// </summary>
    /// <param name="group">The global effect group.</param>
    /// <param name="resetInformation">The reset information, or null if not applicable.</param>
    /// <returns>True if the global activation count was registered successfully; otherwise, false.</returns>
    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, ResetInformation? resetInformation = null);

    /// <summary>
    /// Registers the handler activation count for the specified effect group.
    /// </summary>
    /// <param name="group">The handler effect group.</param>
    /// <param name="resetInformation">The reset information, or null if not applicable.</param>
    /// <param name="attachedCharacter">A character that the activation count is attached to in addition to a card.</param>
    /// <returns>True if the handler activation count was registered successfully; otherwise, false.</returns>
    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, ResetInformation? resetInformation = null, GameCharacterId? attachedCharacter = null);

    /// <summary>
    /// Removes an ability from the ability repository.
    /// </summary>
    /// <param name="ability">The unique identifier of the ability.</param>
    /// <returns>True if an ability was found and removed; otherwise, false.</returns>
    /// <remarks>It does not mutate game state unless it resets the ability, which must be registered.</remarks>
    public bool RemoveAbility(AbilityId ability);

    /// <summary>
    /// Resets a single registered ability.
    /// </summary>
    /// <param name="ability">The registered ability to reset.</param>
    /// <returns>True if the ability was reset successfully; otherwise, false.</returns>
    [MutatesGameState]
    public bool ResetAbility(RegisteredAbility ability);

    /// <summary>
    /// Resets all abilities for a reset event.
    /// </summary>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>The abilities that got reset.</returns>
    [MutatesGameState]
    public IEnumerable<RegisteredAbility> ResetAbilities(ResetEvent resetEvent);
    
    /// <summary>
    /// Resets all the abilities for specific handlers (cards or characters).
    /// </summary>
    /// <param name="handlers">The handlers that we should reset the abilities for.</param>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>The abilities that got reset.</returns>
    [MutatesGameState]
    public IEnumerable<RegisteredAbility> ResetAbilitiesForHandlers(IEnumerable<AbilityHandler> handlers, ResetEvent resetEvent);

    /// <summary>
    /// Resets all activation counts for the specified reset event.
    /// </summary>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>True if activation counts were reset; otherwise, false.</returns>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public bool ResetActivationCounts(ResetEvent resetEvent);

    /// <summary>
    /// Resets the activation count for a specific handler group.
    /// </summary>
    /// <param name="handlerEffectGroup">The handler effect group to reset.</param>
    /// <returns>If the activation count was reset.</returns>
    public bool ResetActivationCountForHandlerGroup(HandlerEffectGroup handlerEffectGroup);

    /// <summary>
    /// Resets all activation counts attached to specific handlers for the specified reset event.
    /// </summary>
    /// <param name="handlers">The handlers that we should reset for.</param>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>True if activation counts were reset; otherwise, false.</returns>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public bool ResetActivationCountsForHandlers(IEnumerable<AbilityHandler> handlers, ResetEvent resetEvent);

    /// <summary>
    /// Sets the activation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The activation function to set.</param>
    /// <remarks>Generally, effects cannot check against the activation condition so state does not get mutated when this is updated.</remarks>
    public void SetActivation(AbilityId abilityId, Abstractions.Delegates.ConditionFunc value);

    /// <summary>
    /// Sets the activating state for the specified ability.
    /// </summary>
    /// <param name="ability">The ability for which to set the activating state.</param>
    /// <param name="isActivating">The activating state to set.</param>
    /// <returns>If the activating state was successfully set.</returns>
    [MutatesGameState]
    public bool SetActivating(RegisteredAbility ability, bool isActivating);

    /// <summary>
    /// Sets the activation limit for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The activation limit to set, or null to remove.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetActivationLimit(AbilityId abilityId, ActivationCountLimit? value);

    /// <summary>
    /// Sets the ability type for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The ability type to set.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    [MutatesGameState]
    public void SetAbilityType(AbilityId abilityId, AbilityType value);

    /// <summary>
    /// Sets the ability type modifier for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The ability type modifier to set.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier value);

    /// <summary>
    /// Sets the category effect icon for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The category effect icon to set.</param>
    [MutatesGameState]
    public void SetCategoryEffectIcon(AbilityId abilityId, uint value);

    /// <summary>
    /// Sets the category keyword ability for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The category keyword ability to set.</param>
    [MutatesGameState]
    public void SetCategoryKeywordAbility(AbilityId abilityId, uint value);

    /// <summary>
    /// Sets the category keyword effect for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The category keyword effect to set.</param>
    [MutatesGameState]
    public void SetCategoryKeywordEffect(AbilityId abilityId, uint value);

    /// <summary>
    /// Sets the category timing for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The category timing to set.</param>
    [MutatesGameState]
    public void SetCategoryTiming(AbilityId abilityId, uint value);

    /// <summary>
    /// Sets the integer label for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The ability label.</param>
    public void SetLabel(AbilityId abilityId, int value);

    /// <summary>
    /// Sets the related object label for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The related object: any identifier in the rules engine, or <see cref="LabelObject.None"/> to clear it.</param>
    public void SetLabelObject(AbilityId abilityId, LabelObject value);

    /// <summary>
    /// Sets the condition function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The condition function to set.</param>
    [MutatesGameState]
    public void SetCondition(AbilityId abilityId, Abstractions.Delegates.ConditionFunc value);

    /// <summary>
    /// Sets the description for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The description to set, or null to remove.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetDescription(AbilityId abilityId, StringIdentifier? value);

    /// <summary>
    /// Sets the applied effect for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The applied effect to set.</param>
    [MutatesGameState]
    public void SetEffect(AbilityId abilityId, AppliedEffect value);

    /// <summary>
    /// Sets the trigger event for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The trigger event to set.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetEvent(AbilityId abilityId, TriggerEvent value);

    /// <summary>
    /// Sets the reason modifier for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The reason modifier to set.</param>
    public void SetReasonModifier(AbilityId abilityId, Reason value);

    /// <summary>
    /// Sets the active location for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="location">The location in which the ability is active.</param>
    [MutatesGameState]
    public void SetLocation(AbilityId abilityId, Location location);

    /// <summary>
    /// Sets the operation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The operation function to set, or null to remove.</param>
    /// <remarks>As effects do not run the operation when while checking continuous conditions, this is generally not mutating the game state.</remarks>
    public void SetOperation(AbilityId abilityId, OperationFunc? value);

    /// <summary>
    /// Sets the operational override function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The operational override function to set.</param>
    /// <remarks>As effects do not execute mandatory when while checking continuous conditions, this is generally not mutating the game state.</remarks>
    public void SetMandatoryWhen(AbilityId abilityId, ConditionFunc value);

    /// <summary>
    /// Sets the properties for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The properties to set.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetProperties(AbilityId abilityId, AbilityProperty value);

    /// <summary>
    /// Sets the reset information for the specified ability.
    /// </summary>
    /// <remarks>
    /// When the ability is registered, the existing reset-event index entries and
    /// countdown entry are removed before applying <paramref name="value" />, then
    /// the index is rebuilt to reflect the new <see cref="ResetInformation" />.
    /// </remarks>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The reset information to set.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetResetInformation(AbilityId abilityId, ResetInformation value);
    
    /// <summary>
    /// Sets the source registration details for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="sourceRegistrationDetails">The source registration details to set.</param>
    public void SetSourceDetails(AbilityId abilityId, AbilitySourceDetails? sourceRegistrationDetails);

    /// <summary>
    /// Sets the active target condition for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="target">The target function to evaluate when evaluating the continuous operation.</param>
    /// <remarks>As this is a rules engine unique property, it will not mutate game state.</remarks>
    public void SetTarget(AbilityId abilityId, TargetFunc target);
    
    /// <summary>
    /// Sets the target location for a specified continuous ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="ownerLocation">The locations that it affects of the owner.</param>
    /// <param name="opponentLocation">The locations that it affects of the owner's opponent.</param>
    [MutatesGameState]
    public void SetTargetLocation(AbilityId abilityId, Location ownerLocation, Location opponentLocation);

    /// <summary>
    /// Sets the value function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The value function to set, or null to remove.</param>
    [MutatesGameState]
    public void SetValue(AbilityId abilityId, ValueFunc? value);

    /// <summary>
    /// Resets an ability but keeps it tracked, so it can be re-registered again later.
    /// Should typically only be used for removing and re-activating abilities gained via a continuous applied effect.
    /// </summary>
    /// <param name="abilityId">The ability identifier to unregister.</param>
    /// <returns>If the ability was successfully unregistered.</returns>
    [MutatesGameState]
    public bool UnregisterAbility(AbilityId abilityId);
}