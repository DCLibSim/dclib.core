namespace DCLib.Core.Repositories.AbilityRepository.Models;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Game.Models;

internal sealed record EventProperties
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
    public Player? ReasonPlayer => ReasonAbility?.HandlerPlayer;

}
