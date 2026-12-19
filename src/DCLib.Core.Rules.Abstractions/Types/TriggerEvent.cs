namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Denotes when a triggered or immediate ability is triggered.
/// </summary>
/// <remarks>
/// A trigger event is a single id, not a set of flags: an ability listens to exactly one event, and an ability that should react to two events is
/// registered twice. The built-in events are numbered 1 upwards, and they are never combined. A custom event is any value
/// from <see cref="Custom"/> up to <see cref="int.MaxValue"/>, which the engine never interprets. (Lua numbers are doubles that hold whole numbers exactly up to 2^53, so ids are kept below 2^31.)
/// </remarks>
public enum TriggerEvent : uint
{
    /// <summary>
    /// An unknown trigger event, should not be used.
    /// </summary>
    None = 0,
    /// <summary>
    /// If an attack is declared.
    /// </summary>
    AttackDeclaration = 2,
    /// <summary>
    /// If an instance is deleted from the battle area.
    /// </summary>
    Deleted = 3,
    /// <summary>
    /// If a card was added to a player's security.
    /// </summary>
    SecurityAdded = 4,
    /// <summary>
    /// If a card was added to a player's security.
    /// </summary>
    SecurityRemoved = 5,
    /// <summary>
    /// The first step in the unsuspend phase.
    /// </summary>
    TurnStart = 6,
    /// <summary>
    /// The first step in the draw phase.
    /// </summary>
    DrawStart = 7,
    /// <summary>
    /// The first step in the breeding phase.
    /// </summary>
    BreedingStart = 8,
    /// <summary>
    /// The first step in the main phase.
    /// </summary>
    MainStart = 9,
    /// <summary>
    /// When the current turn starts ending.
    /// </summary>
    TurnEnd = 10,
    /// <summary>
    /// When a character digivolves. This includes variants, such as DNA Digivolution, Burst Digivolve, and App Fusion.
    /// </summary>
    Digivolved = 11,
    /// <summary>
    /// When an attack reaches the counter timing.
    /// </summary>
    Counter = 12,
    /// <summary>
    /// When an attack is blocked by a Blocker character.
    /// </summary>
    Block = 13,
    /// <summary>
    /// When a battle has been won.
    /// </summary>
    WinBattle = 14,
    /// <summary>
    /// When a battle has been completed.
    /// </summary>
    EndOfBattle = 15,
    /// <summary>
    /// When an attack has been completed.
    /// </summary>
    EndOfAttack = 16,
    /// <summary>
    /// When a card is linked to a Character.
    /// </summary>
    Linked = 17,
    /// <summary>
    /// If a card(s) is played, regardless of whether it was an effect or not.
    /// </summary>
    Played = 18,
    /// <summary>
    /// The timing in which Assembly and DigiXros occur, exclusively used .
    /// </summary>
    PlayInterrupt = 19,
    /// <summary>
    /// Card is added to the hand.
    /// </summary>
    ToHand = 20,
    /// <summary>
    /// A cards is added to hand by drawing.
    /// </summary>
    Draw = 21,
    /// <summary>
    /// Cards were sent to the trash. The event's target cards are the trashed cards.
    /// </summary>
    Trashed = 22,
    /// <summary>
    /// An Option card was Used: its Use Procedure paid the cost and its Main effect was activated.
    /// </summary>
    OptionUsed = 40,
    /// <summary>
    /// When a Digimon or Tamer gets suspended.
    /// </summary>
    Suspended = 41,
    /// <summary>
    /// When a Digimon is unsuspended.
    /// </summary>
    Unsuspend = 42,
    /// <summary>
    /// The first custom trigger event. Every value from here up is a custom event that a script defines and the engine treats as opaque.
    /// Everything below it, other than the named events, is not an event.
    /// </summary>
    Custom = 1000000000,
}
