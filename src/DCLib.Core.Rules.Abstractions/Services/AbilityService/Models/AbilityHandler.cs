namespace DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;

using Abstractions.Models;
using Types;

/// <summary>
/// A discriminated union between either a <see cref="GameCard"/> or a <see cref="GameInstance"/>.
/// It is used for determining the handler of an ability.
/// </summary>
public readonly struct AbilityHandler
{
    private readonly GameCardId? card;

    private readonly GameInstanceId? instance;

    private readonly Player? player;

    private AbilityHandler(GameCardId card)
    {
        this.card = card;
    }

    private AbilityHandler(GameInstanceId instance)
    {
        this.instance = instance;
    }

    private AbilityHandler(Player player)
    {
        this.player = player;
    }
    
    /// <summary>
    /// Indicates if this handler represents a game card.
    /// </summary>
    public bool IsCard => card != null;
    
    /// <summary>
    /// Indicates if this handler represents a game instance.
    /// </summary>
    public bool IsInstance => instance != null;
    
    /// <summary>
    /// Indicates if this handler represents a player.
    /// </summary>
    public bool IsPlayer => player != null;
    
    /// <summary>
    /// Gets the underlying value of the handler, which can be a card, instance, or player.
    /// </summary>
    public object Value => (card as object) ?? (instance as object) ?? throw new InvalidOperationException("AbilityHandler has no value.");

    /// <summary>
    /// Matches the handler type and executes the appropriate function.
    /// </summary>
    /// <typeparam name="T">The return type of the match functions.</typeparam>
    /// <param name="onCard">Function to execute if the handler is a card.</param>
    /// <param name="onInstance">Function to execute if the handler is an instance.</param>
    /// <param name="onPlayer">Function to execute if the handler is a player.</param>
    /// <returns>The result of the executed function.</returns>
    public T Match<T>(Func<GameCardId, T> onCard, Func<GameInstanceId, T> onInstance, Func<Player, T> onPlayer)
    {
        if (IsCard)
        {
            return onCard(card!.Value);
        }

        if (IsInstance)
        {
            return onInstance(instance!.Value);
        }

        if (IsPlayer)
        {
            return onPlayer(player!.Value);
        }
        
        throw new InvalidOperationException("AbilityHandler has no value.");
    }
    
    // Implicit conversions
    /// <summary>
    /// Implicitly converts a GameCardId to an AbilityHandler.
    /// </summary>
    /// <param name="card">The game card ID to convert.</param>
    /// <returns>An AbilityHandler representing the card.</returns>
    public static implicit operator AbilityHandler(GameCardId card) => new(card);
    
    /// <summary>
    /// Implicitly converts a GameInstanceId to an AbilityHandler.
    /// </summary>
    /// <param name="instance">The game instance ID to convert.</param>
    /// <returns>An AbilityHandler representing the instance.</returns>
    public static implicit operator AbilityHandler(GameInstanceId instance) => new(instance);

    /// <summary>
    /// Implicitly converts a Player to an AbilityHandler.
    /// </summary>
    /// <param name="player">The player to convert.</param>
    /// <returns>An AbilityHandler representing the player.</returns>
    public static implicit operator AbilityHandler(Player player) => new(player);
}