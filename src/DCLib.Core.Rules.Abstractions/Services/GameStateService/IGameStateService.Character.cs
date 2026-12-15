namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Suspends the specified characters, then raises the Suspended event once for the characters that were suspended.
    /// </summary>
    /// <remarks>
    /// The event's reason is that of whatever is executing: an effect's operation, or a procedure being performed. Characters that are already
    /// suspended are skipped and not counted.
    /// </remarks>
    /// <param name="characters">The characters to suspend.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many characters were suspended.</returns>
    public Task<int> Suspend(IEnumerable<GameCharacterId> characters, CancellationToken cancellationToken = default);
}
