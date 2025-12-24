namespace DCLib.Core.Game;

using System;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Extensions;
using DCLib.Core.Game.Models;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.InstanceService;
using NLua;
using Services.GameCardService;

internal sealed class Game
{
    private readonly Dictionary<Player, GameField> players;

    private readonly IAbilityService abilityService;

    private readonly GameCardService gameCardService;

    private readonly IUpdateInstanceService updateInstanceService;

    private int gameMemory = 0;

    internal AbilityStack AbilityStack { get; }

    internal AbilityStack ImmediateAbilityStack { get; }

    public Game(IEnumerable<Card> player0, IEnumerable<Card> player1)
    {
        this.abilityService = new AbilityService();
        this.updateInstanceService = new InstanceService();
        this.gameCardService = new GameCardService(player0, player1, this.abilityService);

        this.players = [];
        this.players.Add(0, new GameField(0, gameCardService.GetCardsForPlayer(0)));
        this.players.Add(1, new GameField(1, player1Cards));

        this.AbilityStack = new();
        this.ImmediateAbilityStack = new();

        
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
    /// <param name="reasonAbility">The ability causing the card to be played.</param>
    /// <param name="targetPlayer">The player that will play the game card.</param>
    public void PlayCard(Player sourcePlayer, GameCard gameCard, Ability? reasonAbility = null, Player? targetPlayer = null)
    {
        targetPlayer ??= sourcePlayer;

        // Pay memory cost.
        var cost = sourcePlayer == 1 ? -gameCard.CardData.Cost : gameCard.CardData.Cost;
        this.gameMemory -= cost;

        // Plays the card to the battle area as a new instance.
        CreateGameInstance(targetPlayer.Value, Location.BattleArea, gameCard);

        abilityService.TriggerAbilitiesByEvent(TriggerEvent.Played, new()
        {
            Targets = [gameCard],
            TargetPlayer = targetPlayer,
            ReasonAbility = reasonAbility,
        });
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
    /// <returns>The unique identifier of the game instance.</returns>
    private GameInstanceId? CreateGameInstance(Player targetPlayer, Location location, GameCard gameCard)
    {
        var newInstance = updateInstanceService.CreateInstance(targetPlayer, location, gameCard, players[targetPlayer]);
        return newInstance?.FieldIdentifier;
    }
}
