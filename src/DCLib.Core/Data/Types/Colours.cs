namespace DCLib.Core.Data.Types;

/// <summary>
/// The available colours for a card.
/// </summary>
[Flags]
public enum Colour
{
    /// <summary>
    /// A card with no colours, should not be used.
    /// Is a default value.
    /// </summary>
    None = 0,
    /// <summary>
    /// Red.
    /// </summary>
    Red = 1 << 0,
    /// <summary>
    /// Blue.
    /// </summary>
    Blue = 1 << 1,
    /// <summary>
    /// Yellow.
    /// </summary>
    Yellow = 1 << 2,
    /// <summary>
    /// Green.
    /// </summary>
    Green = 1 << 3,
    /// <summary>
    /// Purple.
    /// </summary>
    Purple = 1 << 4,
    /// <summary>
    /// Black.
    /// </summary>
    Black = 1 << 5,
    /// <summary>
    /// White.
    /// </summary>
    White = 1 << 6
}