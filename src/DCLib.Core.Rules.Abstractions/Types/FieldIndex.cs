namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Pre-defined special constants for indexes when moving a card(s) to zones that care about order, and when placing a card among a character's digivolution cards.
/// </summary>
/// <remarks>
/// Any other non-negative number is that position counted from the first, and a position past the end is treated as <see cref="Last"/>.
/// </remarks>
public static class FieldIndex
{
    /// <summary>
    /// The last card in the zone. Also considered the bottom of the zone, as it will be seen last.
    /// </summary>
    public const int Last = -1;

    /// <summary>
    /// The first card in the zone. Also considered the top card of the zone, as it will be seen first.
    /// For digivolution cards, this is directly under the character's top card.
    /// </summary>
    public const int First = 0;
}
