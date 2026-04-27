namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using DCLib.Core.Data;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;
using Repositories.GameCharacterRepository;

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
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly AbilityService abilityService;
    private readonly IGameCharacterRepository gameCharacterRepository;

    public GameStateService(IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        AbilityService abilityService)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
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

    public GameCharacterId CreateCharacterOnField(Player player, GameCardId topCard, Location location)
    {
        var character = gameCharacterRepository.Create(topCard);
        gameFieldRepository.AddCharacter(player, character.CharacterIdentifier, location);
        return character.CharacterIdentifier;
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
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .SelectMany(i => gameCharacterRepository.GetAllCardsInCharacter(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.BreedingArea))
            {
                var cards = gameFieldRepository.GetCharactersInBreedingArea(player)
                    .SelectMany(i => gameCharacterRepository.GetAllCardsInCharacter(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.DigivolutionCard))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                    .SelectMany(i => gameCharacterRepository.GetDigivolutionCards(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.DigivolutionCard))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                    .SelectMany(i => gameCharacterRepository.GetLinkedCards(i) ?? []);
                results.UnionWith(cards);
            }

            if (locations.HasFlag(Location.Instance))
            {
                var cards = gameFieldRepository.GetCharactersInBattleArea(player)
                    .Union(gameFieldRepository.GetCharactersInBreedingArea(player))
                    .Select(i => gameCharacterRepository.GetTopCard(i)!.Value);
                results.UnionWith(cards);
            }

            return results;
        }
    }

    public IEnumerable<GameCharacterId> GetMatchingCharacters(
        Func<GameCharacterId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacterId>? exclude = null,
        params object?[] filterArgs)
    {
        var results = new HashSet<GameCharacterId>();

        if (locationSelf != Location.Unknown)
        {
            results.UnionWith(
                GetCharactersInLocations(referencePlayer, locationSelf)
            );
        }

        if (locationOpponent != Location.Unknown)
        {
            var opponent = Player.InvertPlayer(referencePlayer);
            results.UnionWith(
                GetCharactersInLocations(opponent, locationOpponent)
            );
        }

        if (exclude is not null)
        {
            results.ExceptWith(exclude);
        }

        if (filter is not null)
        {
            results.RemoveWhere(character => !filter(character, filterArgs));
        }

        return results;

        IEnumerable<GameCharacterId> GetCharactersInLocations(Player player, Location locations)
        {
            if (locations == Location.Unknown)
                return Enumerable.Empty<GameCharacterId>();

            var results = new HashSet<GameCharacterId>();

            if (locations.HasFlag(Location.BattleArea))
            {
                results.UnionWith(
                    gameFieldRepository.GetCharactersInBattleArea(player)
                );
            }

            if (locations.HasFlag(Location.BreedingArea))
            {
                results.UnionWith(
                    gameFieldRepository.GetCharactersInBreedingArea(player)
                );
            }

            return results;
        }
    }

    public int GetMemory(Player player)
    {
        return gameStateRepository.GetMemory(player);
    }

    public int PlayCards(IEnumerable<GameCardId> gameCardIds, Player reasonPlayer, Player playToField, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var successfulPlays = 0;
        var targets = new List<GameCharacterId>();

        var gameCards = gameCardIds.Select(cId => gameCardRepository.Get(cId) ?? throw new InvalidOperationException($"Could not find card for {cId}."));
        var totalMemoryCost = ignoreMemoryCost == true ? 0 : gameCards.Sum(c => c.CardData.Cost);

        // Trigger immediate effects.

        // Resolve immediate effects.

        // Perform DigiXros and/or Assembly to reduce play cost.

        // Pay memory cost.
        gameStateRepository.AddMemory(reasonPlayer, -Math.Max(0, totalMemoryCost));

        // Create new field characters.
        foreach (var gameCard in gameCards)
        {
            var character = gameCharacterRepository.Create(gameCard.FieldId);
            gameFieldRepository.AddCharacter(reasonPlayer, character.CharacterIdentifier, Location.BattleArea);

            // Increment the cards played by this action.
            targets.Add(character.CharacterIdentifier);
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
            TargetCharacters = targets,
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

    public (TurnPhase phase, int phaseStep) GetTurnPhase()
    {
        return (gameStateRepository.GetTurnPhase(), gameStateRepository.GetTurnPhaseStep());
    }

    public void DrawCard(Player player)
    {
        DrawCards(player, 1);
    }
}
