namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;
using Data;

/// <summary>
/// Provides internal card queries and card creation operations.
/// </summary>
internal interface ICardService
{
    public bool CardIsPlayable(GameCard card);
    public GameCardId CreateToken(Player player, Card card, Location location);
    public int GetCardMemoryCost(GameCard card);
    public int? GetCardName(GameCard card);
    public string? GetCardSetId(GameCard card);
    public Player GetController(GameCard card);
}
