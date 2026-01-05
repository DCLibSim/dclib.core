namespace DCLib.Core.Game.Models;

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
}