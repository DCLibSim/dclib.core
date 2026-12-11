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

    public Colour GetColour(GameCardId gameCardId) => queryCardService.GetColour(queryCardService.GetCardById(gameCardId));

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

    public Colour GetOptionColour(GameCardId gameCardId) => queryCardService.GetColour(queryCardService.GetCardById(gameCardId));

    public int? GetPlayCost(GameCardId gameCardId) => queryCardService.GetCardPlayCost(queryCardService.GetCardById(gameCardId));

    public string GetSetId(GameCardId gameCardId) => queryCardService.GetCardById(gameCardId).CardData.SetId;

    // TODO: Check against applied effects for added or removed traits.
    public IReadOnlyList<Trait> GetTraits(GameCardId gameCardId) => queryCardService.GetCardById(gameCardId).CardData.Traits.ToList();

    public int? GetUseCost(GameCardId gameCardId)
    {
        // A cost below 0 means the card has no Use cost.
        var useCost = queryCardService.GetCardById(gameCardId).CardData.UseCost;
        return useCost < 0 ? null : useCost;
    }
}
