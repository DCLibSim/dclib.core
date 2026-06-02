namespace DCLib.Core.Rules.EntityServices;

using Abstractions.Models;
using Abstractions.Types;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;

internal sealed class EntityCardService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public EntityCardService(
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
    }
    
    public IEnumerable<GameCardId> GetMatchingCards(
        Func<GameCardId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCardId>? exclude = null,
        params object?[] filterArgs
    )
    {
        var results = new HashSet<GameCardId>();

        if (locationSelf != Location.Unknown)
        {
            results.UnionWith(
                GetCardsInLocations(referencePlayer, locationSelf)
            );
        }

        if (locationOpponent != Location.Unknown)
        {
            var opponent = Player.InvertPlayer(referencePlayer);
            results.UnionWith(
                GetCardsInLocations(opponent, locationOpponent)
            );
        }

        if (exclude is not null)
        {
            results.ExceptWith(exclude);
        }

        if (filter is not null)
        {
            results.RemoveWhere(card => !filter(card, filterArgs));
        }

        return results;

        IEnumerable<GameCardId> GetCardsInLocations(Player player, Location locations)
        {
            if (locations == Location.Unknown)
            {
                return Enumerable.Empty<GameCardId>();
            }

            var allCards = new HashSet<GameCardId>();

            if (locations.HasFlag(Location.Deck))
            {
                allCards.UnionWith(gameFieldRepository.GetCardsInDeck(player));
            }

            if (locations.HasFlag(Location.DigiEggDeck))
            {
                allCards.UnionWith(gameFieldRepository.GetCardsInDigiEggDeck(player));
            }

            if (locations.HasFlag(Location.Hand))
            {
                allCards.UnionWith(gameFieldRepository.GetCardsInHand(player));
            }

            if (locations.HasFlag(Location.Security))
            {
                allCards.UnionWith(gameFieldRepository.GetCardsInSecurity(player));
            }

            if (locations.HasFlag(Location.Trash))
            {
                allCards.UnionWith(gameFieldRepository.GetCardsInTrash(player));
            }

            if (locations.HasFlag(Location.BattleArea))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .SelectMany(i => gameCharacterRepository.GetAllCardsInCharacter(i) ?? []);
                allCards.UnionWith(cards);
            }

            if (locations.HasFlag(Location.BreedingArea))
            {
                var cards = gameFieldRepository.GetCharactersInBreedingArea(player)
                    .SelectMany(i => gameCharacterRepository.GetAllCardsInCharacter(i) ?? []);
                allCards.UnionWith(cards);
            }

            if (locations.HasFlag(Location.DigivolutionCard))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                    .SelectMany(i => gameCharacterRepository.GetDigivolutionCards(i) ?? []);
                allCards.UnionWith(cards);
            }

            if (locations.HasFlag(Location.DigivolutionCard))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                    .SelectMany(i => gameCharacterRepository.GetLinkedCards(i) ?? []);
                allCards.UnionWith(cards);
            }

            if (locations.HasFlag(Location.TopCard))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                    .Select(i => gameCharacterRepository.GetTopCard(i)!.Value);
                allCards.UnionWith(cards);
            }

            return allCards;
        }
    }
}