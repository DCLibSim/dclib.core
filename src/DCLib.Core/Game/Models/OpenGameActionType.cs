namespace DCLib.Core.Game.Models;

/// <summary>
/// The type of action that a player can perform during their main phase.
/// </summary>
public enum OpenGameActionType
{
    None = 0,
    Ability = 1,
    Play = 2,
    Digivolve = 3,
    Attack = 4,
}