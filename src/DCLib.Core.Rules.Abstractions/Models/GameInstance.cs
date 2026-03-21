namespace DCLib.Core.Rules.Abstractions.Models;

using Types;

/// <summary>
/// Represents a Digimon or Tamer instance on the field.
/// Holds only instance state; rules are enforced elsewhere.
/// </summary>
public sealed class GameInstance
{
    /// <summary>
    /// Unique identifier for this instance.
    /// </summary>
    public GameInstanceId FieldIdentifier { get; init; } = new();

    /// <summary>
    /// Cards beneath the top card (digivolution sources).
    /// Order is top → bottom.
    /// </summary>
    public List<GameCardId> DigivolutionCards { get; } = [];
    
    /// <summary>
    /// Cards that have been plugged into (linked) this instance.
    /// </summary>
    /// <remarks>
    /// Game rules dictates that only 1 card can be added to the linked cards at a time,
    /// However, there exist effects that can increase the instance's maximum linked cards,
    /// </remarks>
    public List<GameCardId> LinkedCards { get; } = [];

    /// <summary>
    /// An instance property that defines the maximum number of <see cref="LinkedCards"/>.
    /// </summary>
    public int MaximumLinkedCards { get; set; } = 1;

    /// <summary>
    /// Whether the instance is suspended.
    /// </summary>
    public Position Suspended { get; set; }

    /// <summary>
    /// The card currently defining this instance.
    /// </summary>
    public required GameCardId TopCard { get; set; }
}