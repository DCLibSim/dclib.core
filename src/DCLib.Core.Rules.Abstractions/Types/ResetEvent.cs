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

/// <summary>
/// Splitting a <see cref="ResetEvent"/> flag set into its single timings.
/// </summary>
public static class ResetEventExtensions
{
    // Every bit that a declared member of ResetEvent uses.
    private static readonly int DeclaredBits = Enum.GetValues<ResetEvent>().Aggregate(0, (bits, value) => bits | (int) value);

    /// <summary>
    /// Splits a reset event into its single timings: the declared members that are set, then each remaining set bit on its own.
    /// </summary>
    /// <param name="resetEvent">The reset event to split.</param>
    /// <returns>The single timings. A bit the engine does not name is a custom timing, and is returned as it is.</returns>
    /// <remarks>
    /// Splitting by <c>Enum.GetValues</c> alone drops custom timings, because a bit that is not a declared member is never visited.
    /// The engine never interprets a custom timing: it only keeps abilities and flags under it, and resets them when it fires.
    /// A custom timing must stay below bit 31, since the enum is a signed int and a bit-31 value is negative.
    /// </remarks>
    public static IEnumerable<ResetEvent> Split(this ResetEvent resetEvent)
    {
        foreach (var declared in Enum.GetValues<ResetEvent>())
        {
            if ((resetEvent & declared) > 0)
            {
                yield return declared;
            }
        }

        var customBits = (int) resetEvent & ~DeclaredBits;
        for (var bit = 0; bit < 31; bit++)
        {
            var single = 1 << bit;
            if ((customBits & single) != 0)
            {
                yield return (ResetEvent) single;
            }
        }
    }
}
