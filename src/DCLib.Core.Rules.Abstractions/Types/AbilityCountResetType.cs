namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// At what point the ability's count will reset.
/// </summary>
public enum AbilityCountResetType
{
    /// <summary>
    /// Resets when the turn ends by default.
    /// </summary>
    Turn = 0,
    /// <summary>
    /// The ability count does not reset.
    /// </summary>
    Game = 1,
    /// <summary>
    /// Resets after all immediate abilities have resolved.
    /// </summary>
    ImmediateTriggerResolved = 2,
    /// <summary>
    /// Resets after all triggered abilities have resolved.
    /// </summary>
    TriggerResolved = 3,
}
