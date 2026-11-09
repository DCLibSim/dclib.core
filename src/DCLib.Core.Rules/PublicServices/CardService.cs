namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Models;
using Abstractions.Services.CardService;
using DerivedQueryServices.Cards;

internal sealed class CardService : ICardService
{
    private readonly IQueryCardService queryCardService;

    public CardService(IQueryCardService queryCardService)
    {
        this.queryCardService = queryCardService;
    }

    public int[] GetNames(GameCardId gameCardId)
    {
        var card = queryCardService.GetCardById(gameCardId);

        // TODO: Include card name aliases added by abilities.
        return queryCardService.GetCardName(card) is { } name ? [name] : [];
    }
}
