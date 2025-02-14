namespace DCLib.Core.Data.Types;

/// <summary>
/// The ability type that determines how it activates.
/// </summary>
[Flags]
public enum AbilityType
{
    // Default value for an ability that does not have an ability type.
    // These abilities do nothing.
    Unknown = 0,
    // An ability that is always continuously applying as long as the activation
    // condition is met.
    Continuous = 1 << 0,
    // An ability that can be activated during the Main Phase as long as the activation condition is met.
    Activated = 1 << 1,
    // An ability that gets triggered before it can be chosen for activation.
    // It can only be activated if there is no currently resolving action.
    Triggered = 1 << 2,
    // An ability that gets triggered before an action can be applied.
    // However, it activates before the an action occurs.
    Immediate = 1 << 3,
    // Only applies to Triggered and Immediate effects, determines if the player can cancel
    // their effect selection
    Optional = 1 << 4,
    Mandatory = 1 << 5,
    // Determines whether a Continuous, Triggered, or Immediate effect takes in account the entire
    // field or just the card the ability belongs to.
    Single = 1 << 6,
    Field = 1 << 7,

    // An ability given to the Digimon that has this card as its digivolution card.
    Inherited = 1 << 8,
}