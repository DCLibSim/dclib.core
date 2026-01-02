namespace DCLib.Core.Game.Models;

using DCLib.Core.Data.Types;

/// <summary>
/// A model class that represents the state of a player's field in the game.
/// </summary>
internal sealed record GameField
{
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
    /// The unique identifier of the game instance that exists in the breeding area.
    /// </summary>
    public GameInstanceId? BreedingArea { get; set; }

    /// <summary>
    /// The list of game instances in the battle area for the player.
    /// </summary>
    public List<GameInstanceId> BattleArea { get; } = [];

    /// <summary>
    /// A list of cards that were added to an instance in either the Breeding Area or the Battle Area.
    /// </summary>
    public List<GameCardId> InstanceCards { get; } = [];
}