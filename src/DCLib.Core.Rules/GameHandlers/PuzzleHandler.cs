namespace DCLib.Core.Rules.GameHandlers;

using DCLib.Core.Data;
using DCLib.Core.Rules.AbilityStateServices.Procedures;
using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameHandlerService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.GameplayServices.Attack;
using DCLib.Core.Rules.GameplayServices.PlayerAction;
using DCLib.Core.Rules.GameplayServices.SetUp;
using DCLib.Core.Rules.GameplayServices.Turn;

/// <summary>
/// A game service handler for puzzles and tests specifically.
/// Runs the shared game loop from <see cref="BaseGameHandler"/> and additionally exposes the setup methods
/// that create cards and characters directly, which must not exist on handlers used for real games.
/// Created through dependency injection as <see cref="IPuzzleHandler"/>.
/// </summary>
internal sealed class PuzzleHandler : BaseGameHandler, IPuzzleHandler
{
    private readonly SetUpService setUpService;

    /// <summary>
    /// Creates a puzzle handler from the services needed to drive the game loop and set up puzzles.
    /// </summary>
    /// <param name="gameMessageService">The service used to ask players to make choices.</param>
    /// <param name="triggeredAbilityStackService">The service that tracks triggered abilities.</param>
    /// <param name="playerActionService">The service that performs player actions.</param>
    /// <param name="turnService">The service that tracks turns and phases.</param>
    /// <param name="queryCharacterService">The service used to query characters.</param>
    /// <param name="queryCardService">The service used to query cards.</param>
    /// <param name="attackService">The service that runs the attack steps.</param>
    /// <param name="moveZoneService">The service that moves cards between zones.</param>
    /// <param name="queryFieldService">The service used to query the field.</param>
    /// <param name="resetService">The service that resets abilities on game events.</param>
    /// <param name="procedureService">The service used to validate procedure targets.</param>
    /// <param name="setUpService">The service that sets up the player fields.</param>
    public PuzzleHandler(
        IGameMessageService gameMessageService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        PlayerActionService playerActionService,
        ITurnService turnService,
        IQueryCharacterService queryCharacterService,
        IQueryCardService queryCardService,
        AttackService attackService,
        MoveZoneService moveZoneService,
        IQueryFieldService queryFieldService,
        IResetService resetService,
        IProcedureService procedureService,
        SetUpService setUpService)
        : base(
            gameMessageService,
            triggeredAbilityStackService,
            playerActionService,
            turnService,
            queryCharacterService,
            queryCardService,
            attackService,
            moveZoneService,
            queryFieldService,
            resetService,
            procedureService)
    {
        this.setUpService = setUpService;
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
            default:
                throw new InvalidOperationException("Only TopCard, DigivolutionCard, and LinkedCard are valid locations for adding cards to a character.");
        }
    }

    /// <inheritdoc />
    public GameCharacterId CreateCharacterOnField(Player player, GameCardId topCard, Location location)
    {
        var gameCard = queryCardService.GetCardById(topCard);
        return moveZoneService.CreateCharacter(gameCard, player, location)?.CharacterIdentifier
            ?? throw new InvalidGameOperationException($"Failed to create character from card {topCard}.");
    }
}
