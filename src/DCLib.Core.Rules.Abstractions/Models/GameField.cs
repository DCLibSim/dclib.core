namespace DCLib.Core.Rules.Abstractions.Models;

using Types;

/// <summary>
/// A model class that represents the state of a player's field in the game.
/// </summary>
public sealed record GameField
{
    /// <summary>
    /// Initializes a new game field for the specified player.
    /// </summary>
    /// <param name="player">The player who owns this field.</param>
    public GameField(Player player)
    {
        Player = player;
    }

    /// <summary>
    /// The player this field represents.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// A collection of cards that belong to the player's deck.
    /// </summary>
    public List<GameCardId> Deck { get; init; } = [];
    
    /// <summary>
    /// A collection of cards that belong to the player's Digi-Egg deck.
    /// </summary>
    public List<GameCardId> DigiEggDeck { get; init; } = [];
    
    /// <summary>
    /// A collection of cards that belong to the player's security.
    /// </summary>
    public List<GameCardId> Security { get; } = [];
    
    /// <summary>
    /// A collection of cards that belong to the player's trash.
    /// </summary>
    public List<GameCardId> Trash { get; } = [];
    
    /// <summary>
    /// A collection of cards that belong to the player's hand.
    /// </summary>
    public List<GameCardId> Hand { get; } = [];

    /// <summary>
    /// The unique identifier of the game character that exists in the breeding area.
    /// </summary>
    public GameCharacterId? BreedingArea { get; set; }

    /// <summary>
    /// The list of game characters in the battle area for the player.
    /// </summary>
    public List<GameCharacterId> BattleArea { get; } = [];

    /// <summary>
    /// A list of cards that were added to an instance in either the Breeding Area or the Battle Area.
    /// </summary>
    public List<GameCardId> CharacterCards { get; } = [];

    /// <summary>
    /// A location for characters that have been removed from the field, but their states need to be saved.
    /// All characters in this location should be cleared out before reaching an open game state.
    /// </summary>
    public List<GameCharacterId> Removed { get; } = [];

    /// <summary>
    /// A location for characters that are being played. Their cards have not moved yet.
    /// A character here either enters the field or is discarded when the play finishes or is cancelled.
    /// </summary>
    public List<GameCharacterId> Playing { get; } = [];
}