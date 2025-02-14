namespace DCLib.Core.Data.Types;

/// <summary>
/// Represents icons that denote specific effects or limitations on abilities.
/// </summary>
/// <remarks
/// These icons are used solely for categorisation and do not have any attached logic.
/// </remarks>
[Flags]
public enum EffectIcon
{
    None = 0,
    OncePerTurn = 1,
    TwicePerTurn = 1 << 1,
    ThricePerTurn = 1 << 2,
    Hand = 1 << 3,
    Trash = 1 << 4,
    Breeding = 1 << 5,
    Security = 1 << 6,
}