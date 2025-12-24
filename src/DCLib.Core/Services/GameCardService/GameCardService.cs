namespace DCLib.Core.Services.GameCardService;

using AbilityService;
using Data;
using Data.Types;
using Game;
using Game.Models;

internal sealed class GameCardService
{
    private readonly Dictionary<GameCardId, GameCard> gameCardIdentifiers;

    public GameCardService(IEnumerable<Card> player0, IEnumerable<Card> player1, IAbilityService abilityService)
    {
        var player0Cards = player0.Select(c => MapToGameCard(c, 0, abilityService));
        var player1Cards = player1.Select(c => MapToGameCard(c, 1, abilityService));
        
        this.gameCardIdentifiers = player0Cards.Concat(player1Cards).ToDictionary(c => c.FieldId);
    }

    public IEnumerable<GameCardId> GetCardsForPlayer(Player player)
    {
        return this.gameCardIdentifiers.Values
            .Where(c => c.Owner == player)
            .Select(c => c.FieldId);
    }
    
    private GameCard MapToGameCard(Card card, Player player, IAbilityService abilityService)
    {
        return new GameCard(card, player, abilityService)
        {
            CardData = card,
            CardLocation = card.CardType is CardTypes.DigiEgg ? Location.DigiEggDeck : Location.Deck,
            Owner = player,
            Controller = player
        };
    }
}