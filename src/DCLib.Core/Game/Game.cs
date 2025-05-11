namespace DCLib.Core.Game;

using System;
using System.Collections.Frozen;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Extensions;
using DCLib.Core.Game.Models;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.GameMessageService;

using NLua;

internal sealed class Game
{
    private readonly Dictionary<Player, GameField> players;

    private readonly Dictionary<GameCardId, GameCard> gameCardIdentifiers;

    private readonly Dictionary<GameInstanceId, GameInstance> gameInstanceIdentifiers;

    private readonly IAbilityService abilityService;

    private readonly IGameMessageService gameMessageService;

    private int gameMemory = 0;

    internal AbilityStack AbilityStack { get; }

    internal AbilityStack ImmediateAbilityStack { get; }

    public Game(IGameMessageService gameMessageService, IEnumerable<Card> player0, IEnumerable<Card> player1)
    {
        this.gameMessageService = gameMessageService;
        this.abilityService = new AbilityService();

        var player0Cards = player0.Select(c => MapToGameCard(c, 0));
        var player1Cards = player1.Select(c => MapToGameCard(c, 1));

        this.players = [];
        this.players.Add(0, new GameField(0, player0Cards));
        this.players.Add(1, new GameField(1, player1Cards));

        this.AbilityStack = new();
        this.ImmediateAbilityStack = new();

        this.gameCardIdentifiers = player0Cards.Concat(player1Cards).ToDictionary(c => c.FieldId);
        this.gameInstanceIdentifiers = new();

        GameCard MapToGameCard(Card card, Player player)
        {
            return new GameCard(card, player, this.abilityService)
            {
                CardData = card,
                CardLocation = card.CardType is CardTypes.DigiEgg ? Location.DigiEggDeck : Location.Deck,
                Owner = player,
                Controller = player
            };
        }
    }

    /// <summary>
    /// Draws a number of cards for a player.
    /// </summary>
    /// <param name="sourcePlayer">The player whose effect is causing the draw.</param>
    /// <param name="toDraw">The number of cards to draw.</param>
    /// <param name="targetPlayer">The player that will draw.</param>
    public void Draw(Player sourcePlayer, int toDraw, Player? targetPlayer = null)
    {
        targetPlayer ??= sourcePlayer;
        var targetField = players[targetPlayer.Value];
        var cardsDrawn = targetField.Draw(toDraw);
        foreach (var fieldId in cardsDrawn)
        {
            gameCardIdentifiers[fieldId].CardLocation = Location.Hand;
        }
    }

    /// <summary>
    /// Retrieves the game card associated with the particular field id.
    /// </summary>
    /// <param name="fieldId">The field id to find.</param>
    /// <returns>The card that is associated with the field id.</returns>
    public GameCard? GetCardFromFieldId(Guid fieldId)
    {
        return gameCardIdentifiers.GetValueOrDefault(fieldId);
    }

    /// <summary>
    /// Returns a list of actions that the user can choose during an open game state.
    /// </summary>
    public void GetOpenGameStateOptions()
    {

    }

    /// <summary>
    /// Plays a Digimon or Tamer to the field.
    /// </summary>    
    /// <param name="sourcePlayer">The player that owns the effect that is playing a card.</param>
    /// <param name="gameCard">The card to play to the field.</param>
    /// <param name="targetPlayer">The player that will play the game card.</param>
    public void PlayCard(Player sourcePlayer, GameCard gameCard, Ability? reasonAbility = null, Player? targetPlayer = null)
    {
        targetPlayer ??= sourcePlayer;

        // Pay memory cost.
        var cost = sourcePlayer == 1 ? -gameCard.CardData.Cost : gameCard.CardData.Cost;
        this.gameMemory -= cost;

        // Plays the card to the battle area as a new instance.
        CreateGameInstance(targetPlayer.Value, Location.BattleArea, gameCard);

        var abilities = abilityService.GetTriggeredAbilities(TriggerEvent.Played, [gameCard], targetPlayer.Value, reasonAbility, sourcePlayer);
        AbilityStack.AddToPendingTrigger(abilities);
    }

    /// <summary>
    /// Recovers a number of cards for a player.
    /// </summary>
    /// <param name="sourcePlayer">The player whose effect is causing the recovery.</param>
    /// <param name="toDraw">The number of cards to recover.</param>
    /// <param name="targetPlayer">The player that will recover.</param>
    public void Recover(Player sourcePlayer, int toDraw, Player? targetPlayer = null)
    {
        targetPlayer ??= sourcePlayer;
        var targetField = players[targetPlayer.Value];
        var cardsDrawn = targetField.Recover(toDraw);
        foreach (var fieldId in cardsDrawn)
        {
            gameCardIdentifiers[fieldId].CardLocation = Location.Security;
        }
    }

    /// <summary>
    /// Sets up the game initially for each player.
    /// </summary>
    public Task SetUpGameAsync()
    {
        var initialisedCards = gameCardIdentifiers.ToDictionary(kv => kv.Key, kv => MapToMessageCard(kv.Value));
        gameMessageService.InitialiseGame(initialisedCards);

        Draw(0, 5);
        Draw(1, 5);
        
        // Request player's input for mulligan.
        Recover(0, 5);
        Recover(0, 5);

        return Task.CompletedTask;
    }

    internal static void RegisterFunctions(Lua lua)
    {
        lua.RegisterFunction<Game>(nameof(Draw));
        lua.RegisterFunction<Game>(nameof(PlayCard));
        lua.RegisterFunction<Game>(nameof(Recover));
    }

    /// <summary>
    /// Creates a game instance based off of a card in the game.
    /// </summary>
    /// <param name="targetPlayer">The player whose field the instance will be created on.</param>
    /// <param name="location">Whether the instance will be part of the breeding area or battle area.</param>
    /// <param name="gameCard">The card to create the instance from.</param>
    /// <param name="sourcePlayer">The player who is responsible for creating the instance.</param>
    /// <returns>The unique identifier of the game instance.</returns>
    private GameInstanceId? CreateGameInstance(Player targetPlayer, Location location, GameCard gameCard)
    {
        // Game Instances can only be created on the field in the breeding area or battle area.
        if (location is not Location.BreedingArea and not Location.BattleArea)
        {
            return null;
        }

        var targetField = players[targetPlayer];
        if (location is Location.BreedingArea && targetField.BreedingArea is not null)
        {
            return null;
        }

        gameCard.CardLocation = location;
        var newInstance = new GameInstance
        {
            FieldIdentifier = new(),
            Location = location,
            TopCard = gameCard
        };

        this.gameInstanceIdentifiers.Add(newInstance.FieldIdentifier, newInstance);
        
        if (location is Location.BattleArea)
        {
            targetField.BattleArea.Add(newInstance.FieldIdentifier);
        }
        else if (location is Location.BreedingArea)
        {
            targetField.BreedingArea = newInstance.FieldIdentifier;
        }

        return newInstance.FieldIdentifier;
    }

    private MessageCardData MapToMessageCard(GameCard gameCard)
    {
        return new MessageCardData
        {
            FieldIdentifier = gameCard.FieldId.ToGuid(),
            Controller = gameCard.Controller,
            Owner = gameCard.Owner,
            CardLocation = gameCard.CardLocation,
            IsFaceup = gameCard.IsFaceup,
            IsSuspended = false,
        };
    }
}
