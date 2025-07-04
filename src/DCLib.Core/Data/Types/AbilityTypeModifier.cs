namespace DCLib.Core.Data.Types;

/// <summary>
/// A set of modifiers to determine how the ability interacts.
/// </summary>
[Flags]
public enum AbilityTypeModifier
{
    None = 0,
    // Only applies to Triggered and Immediate effects, determines if the player can cancel
    // after selecting the effect without consuming a count limit.
    Optional = 1 << 1,
    // Determines whether a Continuous, Triggered, or Immediate effect takes in account the entire
    // field or just the card the ability belongs to.
    Field = 1 << 2,
    // An ability given to the Digimon that has this card as its digivolution card.
    Inherited = 1 << 3,
}