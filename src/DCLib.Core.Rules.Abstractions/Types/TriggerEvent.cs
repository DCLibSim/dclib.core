namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Denotes when a triggered or immediate ability is triggered.
/// </summary>
[Flags]
public enum TriggerEvent : ulong
{
    /// <summary>
    /// An unknown trigger event, should not be used.
    /// </summary>
    None = 0,
    /// <summary>
    /// If a card(s) is played, regardless of whether it was an effect or not.
    /// </summary>
    Played = 1 << 0,
    /// <summary>
    /// If an attack is declared.
    /// </summary>
    AttackDeclaration = 1 << 1,
    /// <summary>
    /// If an instance is deleted from the battle area.
    /// </summary>
    Deleted = 1 << 2,
    /// <summary>
    /// If a card was added to a player's security.
    /// </summary>
    SecurityAdded = 1 << 3,
    /// <summary>
    /// If a card was added to a player's security.
    /// </summary>
    SecurityRemoved = 1 << 4,
    /// <summary>
    /// The first step in the unsuspend phase.
    /// </summary>
    TurnStart = 1 << 5,
    /// <summary>
    /// The first step in the draw phase.
    /// </summary>
    DrawStart = 1 << 6,
    /// <summary>
    /// The first step in the breeding phase.
    /// </summary>
    BreedingStart = 1 << 7,
    /// <summary>
    /// The first step in the main phase.
    /// </summary>
    MainStart = 1 << 8,
    /// <summary>
    /// When the current turn starts ending.
    /// </summary>
    TurnEnd = 1 << 9,
    /// <summary>
    /// When a character digivolves. This includes variants, such as DNA Digivolution, Burst Digivolve, and App Fusion.
    /// </summary>
    Digivolved = 1 << 10,
    /// <summary>
    /// When an attack reaches the counter timing.
    /// </summary>
    Counter = 1 << 11,
    /// <summary>
    /// When an attack is blocked by a Blocker character.
    /// </summary>
    Block = 1 << 12,
    /// <summary>
    /// When a battle has been won.
    /// </summary>
    WinBattle = 1 << 13,
    /// <summary>
    /// When a battle has been completed.
    /// </summary>
    EndOfBattle = 1 << 14,
    /// <summary>
    /// When an attack has been completed.
    /// </summary>
    EndOfAttack = 1 << 15,
    /// <summary>
    /// When a card is linked to a Character.
    /// </summary>
    Linked = 1 << 16,
    /// <summary>
    /// Card is added to the hand.
    /// </summary>
    ToHand = 1 << 17,
    /// <summary>
    /// Custom trigger event that is associated with a card's identifier instead.
    /// </summary>
    Custom = 1UL << 63,
}
