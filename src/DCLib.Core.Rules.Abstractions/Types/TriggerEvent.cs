namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Denotes when a triggered or immediate ability is triggered.
/// </summary>
[Flags]
public enum TriggerEvent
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
    Attack = 1 << 1,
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
    /// When the current turn starts ending.
    /// </summary>
    TurnEnd = 1 << 5,
}