namespace DCLib.Core.Services.GameStateService;

using DCLib.Core.Data;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Repositories.GameCardRepository;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Repositories.GameInstanceRepository;
using DCLib.Core.Repositories.GameStateRepository;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.AbilityService.Models;

/// <summary>
/// Defines the rules and the actions performable by effects on the game state,
/// and not related to a specific card or instance.
/// </summary>
/// <remarks>
/// Would bundle up actions related to the game field and the game state.
/// </remarks>
internal sealed class GameStateService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameInstanceRepository gameInstanceRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly AbilityService abilityService;

    public GameStateService(IGameCardRepository gameCardRepository,
        IGameInstanceRepository gameInstanceRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        AbilityService abilityService)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameInstanceRepository = gameInstanceRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.abilityService = abilityService;
    }

    public void InitializePlayerFields()
    {
        gameFieldRepository.AddPlayerField(new Player(0), []);
        gameFieldRepository.AddPlayerField(new Player(1), []);
    }

    public GameCardId AddCardToLocation(Player player, Card card, Location location)
    {
        var gameCard = gameCardRepository.Add(card, player);
        gameFieldRepository.AddCard(player, gameCard.FieldId, location);
        return gameCard.FieldId;
    }

    public GameInstanceId CreateInstanceOnField(Player player, GameCardId topCard, Location location)
    {
        var instance = gameInstanceRepository.Create(topCard);
        gameFieldRepository.AddInstance(player, instance.FieldIdentifier, location);
        return instance.FieldIdentifier;
    }

    public int DrawCards(Player player, int number)
    {
        // Enforce legality of drawing cards.

        // Draw any number of cards from the top of the deck up to number.
        var topCards = gameFieldRepository.GetCardsInDeck(player).Take(number);
        var moved = topCards.Select(c => gameFieldRepository.MoveCard(c, Location.Hand));
        return moved.Count(s => s);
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

            var results = new HashSet<GameCardId>();

            if (locations.HasFlag(Location.Deck))
            {
                results.UnionWith(gameFieldRepository.GetCardsInDeck(player));
            }

            if (locations.HasFlag(Location.DigiEggDeck))
            {
                results.UnionWith(gameFieldRepository.GetCardsInDigiEggDeck(player));
            }

            if (locations.HasFlag(Location.Hand))
            {
                results.UnionWith(gameFieldRepository.GetCardsInHand(player));
            }

            if (locations.HasFlag(Location.Security))
            {
                results.UnionWith(gameFieldRepository.GetCardsInSecurity(player));
            }

            if (locations.HasFlag(Location.Trash))
            {
                results.UnionWith(gameFieldRepository.GetCardsInTrash(player));
            }

            if (locations.HasFlag(Location.BattleArea))
            {
                var cards = gameFieldRepository.GetInstancesInBattleArea(player)
                    .SelectMany(i => gameInstanceRepository.GetAllCardsInInstance(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.BreedingArea))
            {
                var cards = gameFieldRepository.GetInstancesInBreedingArea(player)
                    .SelectMany(i => gameInstanceRepository.GetAllCardsInInstance(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.DigivolutionCard))
            {
                var cards = gameFieldRepository.GetInstancesInBattleArea(player)
                    .Union(gameFieldRepository.GetInstancesInBreedingArea(player))
                    .SelectMany(i => gameInstanceRepository.GetDigivolutionCards(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.DigivolutionCard))
            {
                var cards = gameFieldRepository.GetInstancesInBattleArea(player)
                    .Union(gameFieldRepository.GetInstancesInBreedingArea(player))
                    .SelectMany(i => gameInstanceRepository.GetLinkedCards(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.Instance))
            {
                var cards = gameFieldRepository.GetInstancesInBattleArea(player)
                    .Union(gameFieldRepository.GetInstancesInBreedingArea(player))
                    .Select(i => gameInstanceRepository.GetTopCard(i)!.Value);
                results.UnionWith(cards);
            }

            return results;
        }
    }

    public IEnumerable<GameInstanceId> GetMatchingInstances(
        Func<GameInstanceId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameInstanceId>? exclude = null,
        params object?[] filterArgs)
    {
        var results = new HashSet<GameInstanceId>();

        if (locationSelf != Location.Unknown)
        {
            results.UnionWith(
                GetInstancesInLocations(referencePlayer, locationSelf)
            );
        }

        if (locationOpponent != Location.Unknown)
        {
            var opponent = Player.InvertPlayer(referencePlayer);
            results.UnionWith(
                GetInstancesInLocations(opponent, locationOpponent)
            );
        }

        if (exclude is not null)
        {
            results.ExceptWith(exclude);
        }

        if (filter is not null)
        {
            results.RemoveWhere(instance => !filter(instance, filterArgs));
        }

        return results;

        IEnumerable<GameInstanceId> GetInstancesInLocations(Player player, Location locations)
        {
            if (locations == Location.Unknown)
                return Enumerable.Empty<GameInstanceId>();

            var results = new HashSet<GameInstanceId>();

            if (locations.HasFlag(Location.BattleArea))
            {
                results.UnionWith(
                    gameFieldRepository.GetInstancesInBattleArea(player)
                );
            }

            if (locations.HasFlag(Location.BreedingArea))
            {
                results.UnionWith(
                    gameFieldRepository.GetInstancesInBreedingArea(player)
                );
            }

            return results;
        }
    }

    public int PlayCards(IEnumerable<GameCardId> gameCardIds, Player reasonPlayer, Player playToField, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var successfulPlays = 0;
        var targets = new List<GameInstanceId>();

        var gameCards = gameCardIds.Select(cId => gameCardRepository.Get(cId) ?? throw new InvalidOperationException($"Could not find card for {cId}."));
        var totalMemoryCost = ignoreMemoryCost == true ? 0 : gameCards.Sum(c => c.CardData.Cost);

        // Trigger immediate effects.

        // Resolve immediate effects.

        // Perform DigiXros and/or Assembly to reduce play cost.

        // Pay memory cost.
        gameStateRepository.AddMemory(reasonPlayer, -Math.Max(0, totalMemoryCost));

        // Create new field instances.
        foreach (var gameCard in gameCards)
        {
            var instance = gameInstanceRepository.Create(gameCard.FieldId);
            gameFieldRepository.AddInstance(reasonPlayer, instance.FieldIdentifier, Location.BattleArea);

            // Increment the cards played by this action.
            targets.Add(instance.FieldIdentifier);
            successfulPlays++;
        }

        // Trigger on play abilities.
        abilityService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            ReasonAbility = reasonAbility,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = playToField,
            TargetCards = gameCardIds,
            TargetInstances = targets,
        });

        return successfulPlays;
    }

    public bool ShuffleDeck(Player player)
    {
        // Shuffling the deck does not update the field state for the clients, because
        // the clients should have no knowledge as to the order of their deck.
        gameFieldRepository.ShuffleDeck(player);
        return true;
    }

    public Player GetTurnPlayer()
    {
        return gameStateRepository.GetTurnPlayer();
    }

    public void SetMemory(int amount)
    {
        gameStateRepository.SetMemory(amount);
    }
}
