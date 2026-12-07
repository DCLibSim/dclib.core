namespace DCLib.Core.Rules.GameHandlers;

using DCLib.Core.Data;
using DCLib.Core.Rules.Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.GameplayServices.SetUp;

/// <summary>
/// A game service handler for puzzles and tests specifically.
/// Consumes the shared game loop through <see cref="IBaseGameHandler"/> and additionally exposes the setup methods
/// that create cards and characters directly, which must not exist on handlers used for real games.
/// Created through dependency injection as <see cref="IPuzzleHandler"/>.
/// </summary>
internal sealed class PuzzleHandler : IPuzzleHandler
{
    private readonly IBaseGameHandler gameLoop;
    private readonly SetUpService setUpService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly MoveZoneService moveZoneService;

    /// <summary>
    /// Creates a puzzle handler from the shared game loop and the services needed to set up puzzles.
    /// </summary>
    /// <param name="gameLoop">The shared game loop that runs the game.</param>
    /// <param name="setUpService">The service that sets up the player fields.</param>
    /// <param name="queryCardService">The service used to query cards.</param>
    /// <param name="queryCharacterService">The service used to query characters.</param>
    /// <param name="moveZoneService">The service that moves cards between zones.</param>
    public PuzzleHandler(
        IBaseGameHandler gameLoop,
        SetUpService setUpService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService,
        MoveZoneService moveZoneService)
    {
        this.gameLoop = gameLoop;
        this.setUpService = setUpService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.moveZoneService = moveZoneService;
    }

    /// <inheritdoc />
    public Task HandleAsync(CancellationToken cancellationToken = default)
    {
        return gameLoop.HandleAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void InitializeDuelPuzzle()
    {
        setUpService.InitializeFields([], []);
    }

    /// <inheritdoc />
    public GameCardId AddCardToLocation(Player player, Card card, Location location)
    {
        return moveZoneService.CreateCard(player, card, location);
    }

    /// <inheritdoc />
    public GameCardId AddCardToCharacter(Card card, GameCharacterId characterId, Location location)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        var player = queryCharacterService.GetController(character.CharacterIdentifier);
        switch (location & Location.Character)
        {
            case Location.TopCard:
                var cardId = moveZoneService.CreateCard(player, card, Location.Deck);
                var gameCard = queryCardService.GetCardById(cardId);
                moveZoneService.AddCardToCharacterTopCard(gameCard, character);
                return cardId;
            case Location.DigivolutionCard:
                var digivolutionCardId = moveZoneService.CreateCard(player, card, Location.Deck);
                var digivolutionGameCard = queryCardService.GetCardById(digivolutionCardId);
                moveZoneService.AddCardToCharacterBottomDigivolutionCard(digivolutionGameCard, character);
                return digivolutionCardId;
            case Location.LinkedCard:
                var linkedCardId = moveZoneService.CreateCard(player, card, Location.Deck);
                var linkedGameCard = queryCardService.GetCardById(linkedCardId);
                moveZoneService.LinkCardsToCharacter([linkedGameCard], character);
                return linkedCardId;
            case Location.Unknown:
            case Location.Deck:
            case Location.DigiEggDeck:
            case Location.Hand:
            case Location.BreedingArea:
            case Location.BattleArea:
            case Location.Field:
            case Location.Character:
            case Location.Security:
            case Location.Trash:
            case Location.AllZones:
            case Location.Removed:
            case Location.Playing:
            case Location.Revealed:
            default:
                throw new InvalidOperationException("Only TopCard, DigivolutionCard, and LinkedCard are valid locations for adding cards to a character.");
        }
    }

    public (GameCharacterId characterId, GameCardId cardId) AddCharacterOnField(Player player, Card topCard, Location location)
    {
        if ((location & Location.Field) == 0)
        {
            throw new InvalidGameOperationException("Cannot create a character outside of the field.");
        }
        
        var cardId = AddCardToLocation(player, topCard, location | Location.TopCard);
        var characterId = CreateCharacterOnField(player, cardId, location);
        return (characterId, cardId);
    }

    /// <inheritdoc />
    public GameCharacterId CreateCharacterOnField(Player player, GameCardId topCard, Location location)
    {
        var gameCard = queryCardService.GetCardById(topCard);
        return moveZoneService.CreateCharacter(gameCard, player, location)?.CharacterIdentifier
            ?? throw new InvalidGameOperationException($"Failed to create character from card {topCard}.");
    }
}
