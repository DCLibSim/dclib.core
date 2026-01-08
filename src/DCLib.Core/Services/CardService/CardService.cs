namespace DCLib.Core.Services.CardService;

using DCLib.Core.Game.Models;
using DCLib.Core.Repositories.GameCardRepository;

internal sealed class CardService : ICardService
{
    private readonly IGameCardRepository gameCardRepository;

    public CardService(IGameCardRepository gameCardRepository)
    {
        this.gameCardRepository = gameCardRepository;
    }

    public int? GetCardName(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.CardName;
    }
}
