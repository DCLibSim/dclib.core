namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// The ability type that determines how it activates.
/// </summary>
public enum AbilityType
{
    /// <summary>
    /// Default value for an ability that does not have an ability type.
    /// These abilities do nothing.
    /// </summary>
    Unknown = 0,
    /// <summary>
    /// An ability that is always continuously applying as long as the activation
    /// condition is met.
    /// </summary>
    Continuous = 1,
    /// <summary>
    /// An ability that can be activated during the Main Phase as long as the activation condition is met.
    /// </summary>
    Activated = 2,
    /// <summary>
    /// An ability that gets triggered before it can be chosen for activation.
    /// It can only be activated if there is no currently resolving action.
    /// </summary>
    Triggered = 3,
    /// <summary>
    /// An ability that gets triggered before an action can be applied.
    /// However, it activates before the an action occurs.
    /// </summary>
    Immediate = 4,
    /// <summary>
    /// A digivolution procedure that marks a card as being able to digivolve from a character.
    /// This is because Digivolution needs to use the Target function for checking valid characters to digivolve from unlike <see cref="Continuous"/> which
    /// use the Target function to check which ones it affects. 
    /// </summary>
    Digivolve = 5,
}
