namespace DCLib.Core.Services.AbilityService.Models;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;

internal sealed record TriggerParameters
{
    /// <summary>
    /// The cards that the event targeted.
    /// </summary>
    public IEnumerable<GameCard> Targets { get; init; } = [];

    /// <summary>
    /// The player that was affected by the event.
    /// </summary>
    public Player? TargetPlayer { get; init; }

    /// <summary>
    /// The ability that triggered the event.
    /// </summary>
    public Ability? ReasonAbility { get; init; }

    /// <summary>
    /// The player that owned the ability that triggered the event.
    /// </summary>
    public Player? ReasonPlayer => ReasonAbility?.GetHandlerPlayer();

}
