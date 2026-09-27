namespace DCLib.Core.Rules.Models;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Repositories.AbilityRepository;
using DCLib.Core.Rules.Services.Ability;

/// <summary>
/// Represents an ability that has been registered and assigned to a handler.
/// This is a specialized Ability where the Handler is guaranteed to be non-null.
/// </summary>
internal sealed class RegisteredAbility : Ability
{
    public RegisteredAbility() { }
    
    public RegisteredAbility(Ability originalAbility, AbilityHandler handler)
    {
        this.Handler = handler;
        this.AbilityIdentifier = originalAbility.AbilityIdentifier;
        this.OriginalSource = originalAbility.OriginalSource;
        this.Source = originalAbility.Source;
        this.AbilityType = originalAbility.AbilityType;
        this.AbilityTypeModifier = originalAbility.AbilityTypeModifier;
        this.ActivationLimit = originalAbility.ActivationLimit;
        this.CategoryTiming = originalAbility.CategoryTiming;
        this.CategoryKeywordAbility = originalAbility.CategoryKeywordAbility;
        this.CategoryKeywordEffect = originalAbility.CategoryKeywordEffect;
        this.CategoryEffectIcon = originalAbility.CategoryEffectIcon;
        this.Description = originalAbility.Description;
        this.Properties = originalAbility.Properties;
        this.Event = originalAbility.Event;
        this.ResetInformation = originalAbility.ResetInformation;
        this.Location = originalAbility.Location;
        this.Condition = originalAbility.Condition;
        this.Activation = originalAbility.Activation;
        this.Operation = originalAbility.Operation;
        this.Effect = originalAbility.Effect;
        this.Value = originalAbility.Value;
        this.Target = originalAbility.Target;
        this.TargetLocation = originalAbility.TargetLocation;
        this.OptionalOverride = originalAbility.OptionalOverride;
        this.ReasonModifier = originalAbility.ReasonModifier;
        this.Label = originalAbility.Label;
        this.LabelObject = originalAbility.LabelObject;
    }
    
    /// <summary>
    /// The ability's registered handler.
    /// </summary>
    /// <remarks>
    /// Shadows the nullable handler, its purpose is to allow us to safely ignore the nullability
    /// and propagation when used in <see cref="IAbilityRepository"/> and <see cref="AbilityService"/>.
    /// </remarks>
    public new AbilityHandler Handler
    {
        get => base.Handler!.Value;
        init => base.Handler = value;
    }
}