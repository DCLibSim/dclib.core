namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// A set of modifiers to determine how the ability interacts.
/// </summary>
[Flags]
public enum AbilityTypeModifier
{
    /// <summary>
    /// Has no ability type modifier.
    /// </summary>
    None = 0,
    
    /// <summary>
    /// Only applies to Triggered and Immediate effects, determines if the player can cancel
    /// after selecting the effect without consuming a count limit.
    /// </summary>
    Optional = 1 << 0,

    /// <summary>
    /// Determines whether a Continuous, Triggered, or Immediate effect takes in account the entire
    /// field or just the card the ability belongs to.
    /// </summary>
    Field = 1 << 1,
    
    /// <summary>
    /// Determines whether a Continuous ability applies its effects to a player instead of a card or character.
    /// </summary>
    Player = 1 << 2,

    /// <summary>
    /// An ability given to the Digimon that has this card as its digivolution card.
    /// </summary>
    Inherited = 1 << 3,

    /// <summary>
    /// If the ability is treated as a rule instead of an effect.
    /// This allows it to be used inside the Breeding Area and is not treated as an effect for reasons.
    /// </summary>
    Rule = 1 << 4,
}