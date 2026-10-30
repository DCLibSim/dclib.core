namespace DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;

using Abstractions.Models;
using Exceptions;
using Types;

/// <summary>
/// A discriminated union between either a <see cref="GameCard"/> or a <see cref="GameCharacter"/> or <see cref="Player"/>.
/// It is used for determining the handler of an ability.
/// </summary>
public readonly record struct AbilityHandler
{
    private readonly GameCardId? card;

    private readonly GameCharacterId? character;

    private readonly Player? player;

    private AbilityHandler(GameCardId card)
    {
        this.card = card;
    }

    private AbilityHandler(GameCharacterId character)
    {
        this.character = character;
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
    /// Indicates if this handler represents a game character.
    /// </summary>
    public bool IsCharacter => character != null;
    
    /// <summary>
    /// Indicates if this handler represents a player.
    /// </summary>
    public bool IsPlayer => player != null;
    
    /// <summary>
    /// Gets the underlying value of the handler, which can be a card, character, or player.
    /// </summary>
    public object Value => (card as object) ?? (character as object) ?? (player as object) ?? throw new InvalidGameStateException("AbilityHandler has no value.");

    /// <summary>
    /// Grabs the value as a character, will throw an exception otherwise.
    /// </summary>
    /// <exception cref="InvalidOperationException">Throws an exception if the ability handler is not a character.</exception>
    public GameCharacterId AsCharacter => IsCharacter ? character!.Value : throw new InvalidOperationException("AbilityHandler is not a character.");

    /// <summary>
    /// Grabs the value as a card, will throw an exception otherwise.
    /// </summary>
    /// <exception cref="InvalidOperationException">Throws an exception if the ability handler is not a card.</exception>
    public GameCardId AsCard => IsCard ? card!.Value : throw new InvalidOperationException("AbilityHandler is not a card.");

    /// <summary>
    /// Matches the handler type and executes the appropriate function.
    /// </summary>
    /// <typeparam name="T">The return type of the match functions.</typeparam>
    /// <param name="onCard">Function to execute if the handler is a card.</param>
    /// <param name="onCharacter">Function to execute if the handler is a character.</param>
    /// <param name="onPlayer">Function to execute if the handler is a player.</param>
    /// <returns>The result of the executed function.</returns>
    public T Match<T>(Func<GameCardId, T> onCard, Func<GameCharacterId, T> onCharacter, Func<Player, T> onPlayer)
    {
        if (IsCard)
        {
            return onCard(card!.Value);
        }

        if (IsCharacter)
        {
            return onCharacter(character!.Value);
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
    /// Implicitly converts a GameCharacterId to an AbilityHandler.
    /// </summary>
    /// <param name="character">The game character ID to convert.</param>
    /// <returns>An AbilityHandler representing the character.</returns>
    public static implicit operator AbilityHandler(GameCharacterId character) => new(character);

    /// <summary>
    /// Implicitly converts a Player to an AbilityHandler.
    /// </summary>
    /// <param name="player">The player to convert.</param>
    /// <returns>An AbilityHandler representing the player.</returns>
    public static implicit operator AbilityHandler(Player player) => new(player);
}