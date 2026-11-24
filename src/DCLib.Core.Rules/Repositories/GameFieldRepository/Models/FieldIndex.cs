namespace DCLib.Core.Rules.Repositories.GameFieldRepository.Models;

/// <summary>
/// Pre-defined special constants for indexes when moving a card(s) to zones that care about order.
/// </summary>
internal static class FieldIndex
{
    /// <summary>
    /// The last card in the zone. Also considered the bottom of the zone, as it will be seen last.
    /// </summary>
    public const int Last = -1;
    
    /// <summary>
    /// The first card in the zone. Also considered the top card of the zone, as it will be seen first.
    /// </summary>
    public const int First = 0;
}