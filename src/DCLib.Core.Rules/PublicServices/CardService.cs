namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Models;
using Abstractions.Services.CardService;
using Abstractions.Types;
using Data.Types;
using DerivedQueryServices.Cards;

internal sealed class CardService : ICardService
{
    private readonly IQueryCardService queryCardService;

    public CardService(IQueryCardService queryCardService)
    {
        this.queryCardService = queryCardService;
    }

    public Colour GetColour(GameCardId gameCardId) => queryCardService.GetCardById(gameCardId).CardData.CharacterColour;

    public Player GetController(GameCardId gameCardId) => queryCardService.GetController(queryCardService.GetCardById(gameCardId));

    public int GetDp(GameCardId gameCardId) => queryCardService.GetCardById(gameCardId).CardData.Dp;

    public int? GetLevel(GameCardId gameCardId)
    {
        // A level below 1 means the card has no level.
        var level = queryCardService.GetCardById(gameCardId).CardData.Level;
        return level < 1 ? null : level;
    }

    public int[] GetNames(GameCardId gameCardId)
    {
        var card = queryCardService.GetCardById(gameCardId);
        return queryCardService.GetCardNames(card);
    }

    public int? GetPlayCost(GameCardId gameCardId) => queryCardService.GetCardPlayCost(queryCardService.GetCardById(gameCardId));

    // TODO: Check against applied effects for added or removed traits.
    public IReadOnlyList<Trait> GetTraits(GameCardId gameCardId) => queryCardService.GetCardById(gameCardId).CardData.Traits.ToList();
}
