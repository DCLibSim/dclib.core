namespace DCLib.Core.Services.CardService;

using DCLib.Core.Game.Models;

public interface ICardService
{
    bool CardIsPlayable(GameCardId gameCardId);
    public int? GetCardName(GameCardId gameCardId);
}