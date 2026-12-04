namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Pre-defined positions for placing a card in a character's digivolution cards, which are counted from directly under the top card.
/// </summary>
/// <remarks>
/// Any other non-negative number is that position in the stack, and a position past the end places the card at the bottom.
/// </remarks>
public static class DigivolutionCardIndex
{
    /// <summary>
    /// The bottom of the stack, below all of the character's other cards.
    /// </summary>
    public const int Bottom = -1;

    /// <summary>
    /// Directly under the character's top card.
    /// </summary>
    public const int UnderTopCard = 0;
}
