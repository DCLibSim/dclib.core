namespace DCLib.Core.Rules.DerivedAbilityServices.Activate.Models;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// A procedure that is being performed. Procedures happen rather than activate, so they are tracked apart from the abilities that are activating.
/// </summary>
/// <param name="Ability">The procedure ability, or <c>null</c> for a procedure the rules perform that has no ability (such as playing or attacking).</param>
/// <param name="Player">The player performing the procedure.</param>
/// <param name="Reason">The reason that actions taken while the procedure is performed are given.</param>
/// <param name="TriggerEvent">The event the procedure produces, used to classify it.</param>
/// <param name="ActivationDepth">
/// How many abilities were activating when the procedure started. If more are activating than this, an ability activated inside the procedure
/// is the more recent context. Once those finish, the procedure is the current context again.
/// </param>
internal sealed record ExecutingProcedure(
    AbilityId? Ability,
    Player Player,
    Reason Reason,
    TriggerEvent TriggerEvent,
    int ActivationDepth);
