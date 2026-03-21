namespace DCLib.Core.Rules.Abstractions.Services.CardService;

using Models;

public interface ICardService
{
    public bool CardIsPlayable(GameCardId gameCardId);
    public int? GetCardName(GameCardId gameCardId);
}