namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Represents icons that denote specific effects or limitations on abilities.
/// </summary>
/// <remarks>
/// These icons are used solely for categorisation and do not have any attached logic.
/// </remarks>
[Flags]
public enum EffectIcon : uint
{
    /// <summary>
    /// An effect that has no additional icon.
    /// </summary>
    None = 0,
    /// <summary>
    /// An effect with a once per turn icon.
    /// </summary>
    OncePerTurn = 1 << 0,
    /// <summary>
    /// An effect with a 'twice per turn' icon.
    /// </summary>
    TwicePerTurn = 1 << 1,
    /// <summary>
    /// An effect with a thrice per turn icon.
    /// </summary>
    ThricePerTurn = 1 << 2,
    /// <summary>
    /// An effect that can be activated from hand.
    /// </summary>
    Hand = 1 << 3,
    /// <summary>
    /// An effect that can be activated from trash.
    /// </summary>
    Trash = 1 << 4,
    /// <summary>
    /// An effect that can be activated from breeding.
    /// </summary>
    Breeding = 1 << 5,
    /// <summary>
    /// An effect that is active in security.
    /// </summary>
    Security = 1 << 6,
}