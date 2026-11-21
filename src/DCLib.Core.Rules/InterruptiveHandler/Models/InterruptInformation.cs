namespace DCLib.Core.Rules.InterruptiveHandler.Models;

using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// The information about what has concluded after firing all interruptive abilities.
/// </summary>
/// <param name="triggerEvent">The event that this information is related.</param>
/// <param name="cancelAction">Whether the action being interrupted was cancelled.</param>
/// <param name="reducePaidCost">Whether the action being interrupted has its paid cost reduced.</param>
/// <remarks>
/// Use a struct instead of a record, because we need to maintain memory identity in the computer's RAM.
/// It's possible we may need to define reduced pay cost by an integer and its associated causing ability, for a CANNOT_REDUCE_PAID_COST effect.
/// </remarks>
public struct InterruptInformation(TriggerEvent triggerEvent, bool cancelAction = false, int reducePaidCost = 0)
{
    /// <summary>
    /// If the action that was interrupted got cancelled for all targets.
    /// </summary>
    public bool CancelAction { get; set; } = cancelAction;
    
    /// <summary>
    /// If we are cancelling the operation on specific card targets.
    /// </summary>
    public List<GameCardId> CancelledOnCards { get; init; } = [];

    /// <summary>
    /// If we are cancelling the operation on specific character targets.
    /// </summary>
    public List<GameCharacterId> CancelledOnCharacters { get; init; } = [];

    /// <summary>
    /// The paid cost that the event has been reduced by.
    /// </summary>
    public int ReducePaidCost { get; set; } = reducePaidCost;

    /// <summary>
    /// The event that was interrupted and contains this information.
    /// </summary>
    public TriggerEvent TriggerEvent { get; } = triggerEvent;
}