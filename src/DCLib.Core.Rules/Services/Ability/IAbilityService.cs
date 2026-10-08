namespace DCLib.Core.Rules.Services.Ability;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

/// <summary>
/// Provides the rules engine's internal ability operations.
/// </summary>
internal interface IAbilityService
{
    public AbilityId CreateAbility(GameCard source, AbilityHandler handler);
    public AbilityId CreateAbility(AbilityHandler source, AbilityHandler handler, GameCard originalSource);
    public AbilityId CreateAbility(GameCard source);
    public AbilityId CreateAbility(GameCardId source);
    public bool ActivateAbility(RegisteredAbility ability, EventProperties? properties = null);
    public Ability GetAbilityById(AbilityId abilityId);
    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToHandler(AbilityHandler handler);
    public StringIdentifier? GetAbilityDescription(RegisteredAbility ability);
    public AbilityTypeModifier GetAbilityTypeModifier(RegisteredAbility ability);
    public RegisteredAbility? GetCurrentActivatingAbility();
    public GameCard? GetHandlerCard(RegisteredAbility ability);
    public Player GetHandlerPlayer(RegisteredAbility ability);
    public OperationFunc? GetOperation(RegisteredAbility ability);
    public GameCard? GetOriginalSourceCard(RegisteredAbility ability);
    public RegisteredAbility GetRegisteredAbilityById(AbilityId abilityId);
    public GameCard? GetSourceCard(RegisteredAbility ability);
    public TargetFunc GetTarget(RegisteredAbility ability);
    public ValueFunc? GetValue(RegisteredAbility ability);
    public AbilityId RegisterAbility(AbilityId abilityId, AbilityHandler handler);
    public void SetCondition(AbilityId abilityId, ConditionFunc condition);
    public void SetActivation(AbilityId abilityId, ConditionFunc activation);
    public void SetActivationLimit(AbilityId abilityId, ActivationCountLimit? value);
    public void SetEffect(AbilityId abilityId, AppliedEffect effect);
    public void SetOperation(AbilityId abilityId, OperationAction? operation);
    public void SetOperation(AbilityId abilityId, OperationFunc? operation);
    public void SetAbilityType(AbilityId abilityId, AbilityType abilityType);
    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier modifier);
    public void SetEvent(AbilityId abilityId, TriggerEvent triggerEvent);
    /// <summary>
    /// Sets the reason modifier used when the ability's operation triggers game events.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="reasonModifier">The reason to associate with events caused by the ability.</param>
    public void SetReasonModifier(AbilityId abilityId, Reason reasonModifier);
    public void SetDescription(AbilityId abilityId, StringIdentifier? description);
    public void SetLocation(AbilityId abilityId, Location location);
    public void SetTarget(AbilityId abilityId, TargetFunc target);
    public void SetTargetLocation(AbilityId abilityId, Location playerLocation, Location opponentLocation);
    public void SetValue(AbilityId abilityId, ValueFunc? value);
}
