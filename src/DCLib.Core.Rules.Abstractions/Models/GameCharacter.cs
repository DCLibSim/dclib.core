namespace DCLib.Core.Rules.Abstractions.Models;

using Types;

/// <summary>
/// Represents a Digimon or Tamer character on the field.
/// Holds only character state; rules are enforced elsewhere.
/// </summary>
public sealed class GameCharacter
{
    /// <summary>
    /// A getter property to easily retrieve all of the character's top cards.
    /// </summary>
    public IEnumerable<GameCardId> AllCards => [TopCard, ..DigivolutionCards, ..LinkedCards];

    /// <summary>
    /// Unique identifier for this character.
    /// </summary>
    public GameCharacterId Id { get; init; } = new();

    /// <summary>
    /// Cards beneath the top card (digivolution sources).
    /// Order is top → bottom, where the top card is index 0, and the bottom card is last.
    /// </summary>
    public List<GameCardId> DigivolutionCards { get; } = [];
    
    /// <summary>
    /// Cards that have been plugged into (linked) this character.
    /// </summary>
    /// <remarks>
    /// Game rules dictates that only 1 card can be added to the linked cards at a time,
    /// However, there exist effects that can increase the character's maximum linked cards,
    /// </remarks>
    public List<GameCardId> LinkedCards { get; } = [];

    /// <summary>
    /// A character property that defines the maximum number of <see cref="LinkedCards"/>.
    /// </summary>
    public int MaximumLinkedCards { get; set; } = 1;

    /// <summary>
    /// Whether the character is suspended.
    /// </summary>
    public Position Suspended { get; set; }

    /// <summary>
    /// The turn count (the game's turn counter when the character was played) of the turn this character was put onto the field by the play rules,
    /// or <c>null</c> if it was never played that way.
    /// </summary>
    /// <remarks>
    /// Only playing a card (<c>PlayCards</c>) sets it. A character that arrives by any other means, such as moving out of the Breeding Area, has none.
    /// A character cannot attack while this is the current turn count, unless an effect allows it.
    /// </remarks>
    public int? TurnPlayed { get; set; }

    /// <summary>
    /// The card currently defining this character.
    /// </summary>
    public required GameCardId TopCard { get; set; }
}