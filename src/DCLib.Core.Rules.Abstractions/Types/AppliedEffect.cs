namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Determines the effect to apply for a continuous ability.
/// </summary>
public enum AppliedEffect
{
    /// <summary>
    /// No effect to apply, not a continuous ability.
    /// </summary>
    None = 0,
    /// <summary>
    /// A continuous effect that overrides the Value operation of a Digivolve Procedure.
    /// </summary>
    DigivolveRequirementIgnore = 2,
    /// <summary>
    /// A continuous effect that prevents a specified character from digivolving.
    /// </summary>
    CannotDigivolve = 3,
    /// <summary>
    /// A continuous effect that allows a specified character to block during an attack.
    /// </summary>
    Block = 4,
    /// <summary>
    /// A continuous effect that prevents a specified character from suspending at all.
    /// </summary>
    CannotSuspend = 5,
    /// <summary>
    /// A continuous effect that prevents a specified character from declaring an attack.
    /// </summary>
    CannotAttack = 6,
    /// <summary>
    /// A continuous effect that prevents a specified character from blocking.
    /// </summary>
    CannotBlock = 7,
    /// <summary>
    /// Creates a new instance of all a card's <see cref="AbilityTypeModifier.Character"/> abilities as either a inherited or link ability.
    /// </summary>
    DuplicateAsStackAbility = 8,
    /// <summary>
    /// Grants the ability set as its Label Object to a set of characters on the field.
    /// </summary>
    GrantAbilities = 9,
    /// <summary>
    /// An applied effect that prevents handlers from activating abilities.
    /// </summary>
    CannotActivate = 10,
    /// <summary>
    /// An effect that creates an original DP value for Digimon (character) without a DP value. Its value cannot provide a negative number.
    /// </summary>
    /// <remarks>
    /// Currently no existing effect changes the base DP for a non-Character or non-Digimon, so this ability does not make any changes when applied to a card.
    /// </remarks>
    CreateOriginalDp = 11,
    /// <summary>
    /// An effect that changes the base DP value for a Digimon (character) with a DP value.
    /// </summary>
    /// <remarks>
    /// Currently no existing effect changes the base DP for a non-Character or non-Digimon, so this ability does not make any changes when applied to a card.
    /// </remarks>
    ChangeOriginalDp = 12,
    /// <summary>
    /// An effect that adds DP value to a card or character from its original DP. If its value provides a negative number it subtracts instead.
    /// </summary>
    UpdateDp = 13,
    /// <summary>
    /// An effect that makes it so that a character cannot have its DP reduced further than this amount.
    /// </summary>
    SetMinimumDp = 14,
    /// <summary>
    /// Adds an additional Card Type to a Character(s).
    /// </summary>
    /// <remarks>
    /// Currently, no existing effects add types to a Card and is unknown how this may interact.
    /// So this is unimplemented for applying to cards.
    /// </remarks>
    AddCardTypes = 15,
    /// <summary>
    /// Adds or reduces the number of links a character may have on the field.
    /// </summary>
    UpdateMaximumLinks = 16,
    /// <summary>
    /// Applies an immunity to effects.
    /// </summary>
    ImmuneToEffect = 17,
    /// <summary>
    /// Prevents a Card/Character from being deleted.
    /// </summary>
    CannotDelete = 18,
    /// <summary>
    /// Prevents a Card/Character from being returned to the hand.
    /// </summary>
    CannotReturnHand = 19,
    /// <summary>
    /// Prevents a Card/Character from being returned to the Deck.
    /// </summary>
    CannnotReturnDeck = 20,
    /// <summary>
    /// Prevents a Card/Character from being added to Security.
    /// </summary>
    CannotMoveToSecurity = 21,
    /// <summary>
    /// Prevents a Card/Character from being moved back to the Breeding Area.
    /// </summary>
    CannotMoveToBreedingArea = 22,
    /// <summary>
    /// Prevents a Card/Character from being placed as a source card underneath a Character.
    /// </summary>
    CannotPlaceUnderCharacter = 23,
    /// <summary>
    /// Prevents a Character from being removed from the field in general.
    /// </summary>
    CannotLeaveField = 24,
}
