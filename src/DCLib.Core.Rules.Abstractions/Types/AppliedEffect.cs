namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Determines the effect to apply for a continuous ability.
/// </summary>
public enum AppliedEffect : uint
{
    /// <summary>
    /// No effect to apply, not a continuous ability.
    /// </summary>
    None = 0,
    
    #region Miscellaneous Engine
    /// <summary>
    /// Grants the ability set as its Label Object to a set of characters on the field.
    /// </summary>
    /// <remarks>
    /// The value is the number of copies of the ability granted to each targeted character, evaluated per character.
    /// A value of 0 or less grants nothing, and an ability without a Value function grants 1 copy.
    /// </remarks>
    GrantAbilities = 1,
    /// <summary>
    /// Creates a new instance of all a card's <see cref="AbilityTypeModifier.Character"/> abilities as either a inherited or link ability.
    /// </summary>
    DuplicateAsStackAbility = 2,
    /// <summary>
    /// A continuous effect that allows a specified character to block during an attack.
    /// </summary>
    Block = 3,
    /// <summary>
    /// A continuous effect that allows a specified character to attack unsuspended Digimon.
    /// </summary>
    /// <remarks>
    /// The value is evaluated once for each unsuspended Digimon that could be attacked, which is passed as the target character.
    /// A value above 0 allows that Digimon to be attacked. An ability without a Value function allows any of them.
    /// </remarks>
    CanAttackUnsuspended = 4,
    /// <summary>
    /// Unsuspends during the opponent's unsuspend phase as part of a rule.
    /// </summary>
    /// <remarks>
    /// It uses Reboot to denote the applied effect that unsuspends on the opponent's turn as a short-hand.
    /// The ability still has to handle its own filter if it only affects Digimon or Tamers.
    /// It does not denote whether the character has the <see cref="AbilityKeyword.Reboot"/> or ability.
    /// </remarks>
    Reboot = 5,
    /// <summary>
    /// A continuous effect that allows a specified character to attack in the turn it was played, which is how &lt;Rush&gt; works.
    /// </summary>
    /// <remarks>
    /// A character that was played (put onto the field by <c>PlayCards</c>) cannot attack in the turn it was played in.
    /// This effect lifts that restriction. It applies when its value is 1 or more, and an ability without a Value function does not apply.
    /// A Rush keyword ability is a continuous ability with <see cref="AbilityKeyword.Rush"/> as its keyword and this as its effect.
    /// </remarks>
    Rush = 6,
    #endregion
    
    #region Prevention Effects
    /// <summary>
    /// A continuous effect that prevents a specified character from digivolving.
    /// </summary>
    CannotDigivolve = 201,
    /// <summary>
    /// A continuous effect that prevents a specified character from suspending at all.
    /// </summary>
    CannotSuspend = 202,
    /// <summary>
    /// A continuous effect that prevents a specified character from declaring an attack.
    /// </summary>
    CannotAttack = 203,
    /// <summary>
    /// A continuous effect that prevents a specified character from blocking.
    /// </summary>
    CannotBlock = 204,
    /// <summary>
    /// Applies an immunity to effects.
    /// </summary>
    ImmuneToEffect = 205,
    /// <summary>
    /// Prevents a Card/Character from being deleted.
    /// </summary>
    CannotDelete = 206,
    /// <summary>
    /// Prevents a Card/Character from being returned to the hand.
    /// </summary>
    CannotToHand = 207,
    /// <summary>
    /// Prevents a Card/Character from being returned to the Deck.
    /// </summary>
    CannnotToDeck = 208,
    /// <summary>
    /// Prevents a Card/Character from being added to Security.
    /// </summary>
    CannotMoveToSecurity = 209,
    /// <summary>
    /// Prevents a Card/Character from being moved back to the Breeding Area.
    /// </summary>
    CannotMoveToBreedingArea = 210,
    /// <summary>
    /// Prevents a Card/Character from being placed as a source card underneath a Character.
    /// </summary>
    CannotPlaceUnderCharacter = 211,
    /// <summary>
    /// Prevents a Character from being removed from the field in general.
    /// </summary>
    CannotLeaveField = 212,
    /// <summary>
    /// An applied effect that prevents handlers from activating abilities.
    /// </summary>
    CannotActivate = 213,
    /// <summary>
    /// An applied effect that prevents the attacker's attack from being redirected.
    /// </summary>
    CannotRedirect = 214,
    /// <summary>
    /// An applied effect that prevents the character from unsuspending.
    /// </summary>
    CannotUnsuspend = 215,
    #endregion

    #region Modify Properties
    /// <summary>
    /// An effect that creates an original DP value for Digimon (character) without a DP value. Its value cannot provide a negative number.
    /// </summary>
    /// <remarks>
    /// Currently no existing effect changes the base DP for a non-Character or non-Digimon, so this ability does not make any changes when applied to a card.
    /// </remarks>
    CreateOriginalDp = 601,
    /// <summary>
    /// An effect that changes the base DP value for a Digimon (character) with a DP value.
    /// </summary>
    /// <remarks>
    /// Currently no existing effect changes the base DP for a non-Character or non-Digimon, so this ability does not make any changes when applied to a card.
    /// </remarks>
    ChangeOriginalDp = 602,
    /// <summary>
    /// An effect that adds DP value to a card or character from its original DP. If its value provides a negative number it subtracts instead.
    /// </summary>
    UpdateDp = 603,
    /// <summary>
    /// An effect that makes it so that a character cannot have its DP reduced further than this amount.
    /// </summary>
    SetMinimumDp = 604,
    /// <summary>
    /// Adds an additional Card Type to a Character(s).
    /// </summary>
    /// <remarks>
    /// Currently, no existing effects add types to a Card and is unknown how this may interact.
    /// So this is unimplemented for applying to cards.
    /// </remarks>
    AddCardTypes = 605,
    /// <summary>
    /// Adds or reduces the number of links a character may have on the field.
    /// </summary>
    UpdateMaximumLinks = 606,
    /// <summary>
    /// An effect that adds to the number of security cards a Digimon checks when it attacks a player, which is &lt;Security Attack +N&gt;.
    /// If its value provides a negative number it subtracts instead. A Digimon never checks fewer than 0.
    /// </summary>
    UpdateSecurityAttack = 607,
    #endregion

    #region Miscellaneous Other
    /// <summary>
    /// A continuous effect that overrides the Value operation of a Digivolve Procedure.
    /// </summary>
    DigivolveRequirementIgnore = 1001,
    #endregion
    
    /// <summary>
    /// All applied effects after this point are considered custom abilities.
    /// </summary>
    Custom = 1000000000,
}
