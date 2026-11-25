#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
namespace DCLib.Core.Rules.Abstractions.Types;

[Flags]
public enum Location
{
    Unknown = 0,
    /// <summary>
    /// If the card is in the player's deck.
    /// </summary>
    Deck = 1 << 0,
    /// <summary>
    /// If the card is in the player's Digi-Egg deck.
    /// </summary>
    DigiEggDeck = 1 << 1,
    /// <summary>
    /// If the card is in the player's hand.
    /// </summary>
    Hand = 1 << 2,
    /// <summary>
    /// If the card is part of a game instance on the Breeding Area.
    /// </summary>
    BreedingArea = 1 << 3,
    /// <summary>
    /// If the card is part of a game instance on the Battle Area.
    /// </summary>
    BattleArea = 1 << 4,
    /// <summary>
    /// If the card is part of either the <see cref="BreedingArea"/> or <see cref="BattleArea"/>.
    /// </summary>
    Field = BreedingArea | BattleArea,
    /// <summary>
    /// If the card is the top card of a game instance.
    /// </summary>
    TopCard = 1 << 5,
    /// <summary>
    /// If the card is a digivolution card attached to a game instance.
    /// </summary>
    DigivolutionCard = 1 << 6,
    /// <summary>
    /// If the card is linked to a game instance.
    /// </summary>
    LinkedCard = 1 << 7,
    /// <summary>
    /// If the card is part of a character by being either <see cref="TopCard"/>, <see cref="DigivolutionCard"/>, <see cref="LinkedCard"/>.
    /// </summary>
    Character =  TopCard | DigivolutionCard | LinkedCard,
    /// <summary>
    /// If the card is in the player's security stack.
    /// </summary>
    Security = 1 << 8,
    /// <summary>
    /// If the card is in the player's trash.
    /// </summary>
    Trash = 1 << 9,
    /// <summary>
    /// All possible zones combined.
    /// </summary>
    AllZones = (1 << 10) - 1,
    /// <summary>
    /// A zone outside the actual field, that is used for characters
    /// that we need to save the state of before. (e.g. Deletion, etc.)
    /// All characters in this zone should be cleaned out before reaching open game state.
    /// </summary>
    Removed = (1 << 10),

    /// <summary>
    /// A character that is currently being played, but has not entered the field yet.
    /// STUB: nothing in the repositories understands this zone yet.
    /// </summary>
    Playing = (1 << 11),

    /// <summary>
    /// A modifier combined with the zone a card is in (for example <c>Hand | Revealed</c>) while the card is revealed.
    /// A revealed card has not moved zones yet, so its location still includes its zone. It is not counted as part of that zone's contents
    /// and cannot be targeted. Revealing and unrevealing go through <c>IGameFieldRepository</c>, and moving the card to another location ends the reveal.
    /// This is separate from a card being face-up.
    /// </summary>
    Revealed = (1 << 12),
}
