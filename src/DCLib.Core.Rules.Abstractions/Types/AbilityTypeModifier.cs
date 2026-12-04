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
    /// An ability given to the character that has this card as its top card in the stack.
    /// </summary>
    /// <remarks>
    /// This is typically used for original abilities on a card.
    /// </remarks>
    Character = 1 << 3,

    /// <summary>
    /// An ability given to the Digimon that has this card as its digivolution card.
    /// </summary>
    /// <remarks>
    /// This is typically used for original inherited abilities on a card.
    /// </remarks>
    Inherited = 1 << 4,
    
    /// <summary>
    /// An ability given to the Digimon that has this card as its linked card.
    /// </summary>
    /// <remarks>
    /// This is typically used for the original linked abilities for a card.
    /// </remarks>
    Link = 1 << 5,
    
    /// <summary>
    /// Used by the rules engine, to check if an ability is meant to be attached to the instance of a card instead of the card itself.
    /// </summary>
    /// <remarks>
    /// Should not ever be defined by lua, as these modifiers should be exclusive to each other.
    /// </remarks>
    CharacterFromCard = Character | Inherited | Link,

    /// <summary>
    /// If the ability is treated as a rule instead of an effect.
    /// This allows it to be used inside the Breeding Area and is not treated as an effect for reasons.
    /// </summary>
    Rule = 1 << 6,
    
    /// <summary>
    /// Abilities that were granted by another ability, used to separate persistent effects from other continuous effects.
    /// Used to mark abilities created by a triggered/activated-type of ability as a continuous effect. 
    /// </summary>
    Granted = 1 << 7,

    /// <summary>
    /// Marks an <see cref="AbilityType.Immediate"/> ability whose <c>Value</c> is the amount it would reduce the paid cost of the event it interrupts by.
    /// While a card cannot be paid for, the <c>Value</c> of every pre-check ability that would be triggered is added up to decide if the card is still offered to the player.
    /// Only the <c>Value</c> is evaluated for this check, the ability's operation is never run, so the <c>Value</c> must not change the game state.
    /// </summary>
    PreCheck = 1 << 8,
}