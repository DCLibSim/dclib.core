namespace DCLib.Core.Rules.AtomicActions.Character;

using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// A service that performs simple actions against a player.
/// </summary>
internal interface ICharacterActionService
{
    /// <summary>
    /// Suspends a single character.
    /// </summary>
    /// <param name="character">The character to suspend.</param>
    /// <param name="passedReason"></param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>If the character was successfully suspended.</returns>
    public Task<bool> Suspend(GameCharacter character, Reason passedReason = Reason.None, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suspends multiple characters at once, then raises <see cref="DCLib.Core.Rules.Abstractions.Types.TriggerEvent.Suspended"/> once for the characters that were suspended.
    /// </summary>
    /// <remarks>
    /// The event takes its reason from what is executing at the time: the activating ability, or the procedure being performed.
    /// If nothing is executing, it is a rule. No interrupt window is opened, so effects cannot replace the suspension.
    /// </remarks>
    /// <param name="characters">The character(s) to suspend.</param>
    /// <param name="passedReason"></param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of characters that were suspended.</returns>
    public Task<int> Suspend(HashSet<GameCharacter> characters, Reason passedReason = Reason.None, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unsuspends a single character.
    /// </summary>
    /// <param name="character">The character to unsuspend.</param>
    /// <param name="reason"></param>
    /// <param name="cancellationToken"></param>
    /// <returns>If the character was successfully unsuspended.</returns>
    public Task<bool> Unsuspend(GameCharacter character, Reason reason = Reason.None, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unsuspends multiple characters at once.
    /// </summary>
    /// <param name="characters">The character(s) to unsuspend.</param>
    /// <param name="reason"></param>
    /// <param name="cancellationToken"></param>
    /// <returns>The number of characters that were unsuspended.</returns>
    public Task<int> Unsuspend(IEnumerable<GameCharacter> characters, Reason reason = Reason.None, CancellationToken cancellationToken = default);
}