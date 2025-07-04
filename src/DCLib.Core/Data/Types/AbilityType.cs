namespace DCLib.Core.Data.Types;

/// <summary>
/// The ability type that determines how it activates.
/// </summary>
public enum AbilityType
{
    // Default value for an ability that does not have an ability type.
    // These abilities do nothing.
    Unknown = 0,
    // An ability that is always continuously applying as long as the activation
    // condition is met.
    Continuous = 1,
    // An ability that can be activated during the Main Phase as long as the activation condition is met.
    Activated = 2,
    // An ability that gets triggered before it can be chosen for activation.
    // It can only be activated if there is no currently resolving action.
    Triggered = 3,
    // An ability that gets triggered before an action can be applied.
    // However, it activates before the an action occurs.
    Immediate = 4,
}
