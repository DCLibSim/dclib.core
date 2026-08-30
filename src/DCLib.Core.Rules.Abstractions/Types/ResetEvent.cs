namespace DCLib.Core.Rules.Abstractions.Types;
/// <summary>
/// A reset event for when an ability, flag, or activation count would reset.
/// </summary>
[Flags]
public enum ResetEvent
{
    /// <summary>
    /// Never resets.
    /// </summary>
    None = 0,
    /// <summary>
    /// Whenever the card of the flag or ability leaves the current zone.
    /// HOWEVER, the ability activates after moving zone.
    /// </summary>
    /// <remarks>
    /// Should be used for [On Deletion] abilities registered to characters.
    /// </remarks>
    LeaveZoneStackResolved = 1 << 0,
    /// <summary>
    /// Whenever the card of the flag or ability leaves the current zone. 
    /// </summary>
    /// <remarks>
    /// Moving between the Battle Area and Breeding Area inside an Instance does not count
    /// as long as the card remains the same instance.
    /// </remarks>
    LeaveZone = 1 << 1,
    /// <summary>
    /// When the current turn ends.
    /// </summary>
    TurnEnd = 1 << 2,
    /// <summary>
    /// The next time a battle has concluded.
    /// </summary>
    /// <remarks>After all 'end of battle' effects have concluded.</remarks>
    BattleEnd = 1 << 3,
    /// <summary>
    /// The next time an attack ends.
    /// </summary>
    /// <remarks>
    /// After all End of Attack triggers have concluded.
    /// </remarks>
    AttackEnd = 1 << 4,
    /// <summary>
    /// After all active immediate abilities have resolved.
    /// </summary>
    ImmediateTriggerEnd = 1 << 5,
    /// <summary>
    /// After all 'pending activation' abilities have been removed from the stack
    /// or activated.
    /// </summary>
    StackResolved = 1 << 6,
}

/// <summary>
/// Details the reset information for a flag or ability,
/// </summary>
/// <param name="ResetEvent">When it will reset.</param>
/// <param name="Countdown">How many times the reset event must occur before it resets.</param>
public sealed record ResetInformation(ResetEvent ResetEvent, int Countdown = 1);