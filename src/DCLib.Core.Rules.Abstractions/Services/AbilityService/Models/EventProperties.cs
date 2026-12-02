namespace DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;

using Abstractions.Models;
using Types;

/// <summary>
/// Contains properties of a game event that triggered abilities, including targets and context.
/// </summary>
public sealed record EventProperties
{
    /// <summary>
    /// The cards that the event targeted.
    /// </summary>
    public IEnumerable<GameCardId> TargetCards { get; init; } = [];

    /// <summary>
    /// The characters that the event targeted.
    /// </summary>
    public IEnumerable<GameCharacterId> TargetCharacters { get; init; } = [];

    /// <summary>
    /// The player that was affected by the event.
    /// </summary>
    public Player? TargetPlayer { get; init; }

    /// <summary>
    /// The ability that triggered the event.
    /// </summary>
    public AbilityId? ReasonAbility { get; init; }

    /// <summary>
    /// The player that owned the ability that triggered the event.
    /// </summary>
    /// <remarks>
    /// Should be set to either the <see cref="ReasonAbility"/>.Handler if it's a player,
    /// or the Controller of the <see cref="ReasonAbility"/>.Handler if it's a card or instance.
    /// </remarks>
    public Player? ReasonPlayer { get; init; }

    /// <summary>
    /// The full events that are being triggered.
    /// </summary>
    /// <remarks>
    /// An ability is triggered if it listens to any of these events. Typically contains a single event.
    /// </remarks>
    public required IReadOnlyList<TriggerEvent> TriggerEvents { get; init; }

    /// <summary>
    /// Additional information regarding the event, and what may have caused it.
    /// </summary>
    public required Reason EventReason { get; init; } = Reason.None;
}