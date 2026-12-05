namespace DCLib.Core.Rules.Abstractions.Services.GameHandlerService;

/// <summary>
/// The shared game loop contract for every game handler.
/// Drives triggered abilities, attacks, turn and phase transitions and player action choices.
/// It deliberately offers no way to create cards or characters directly.
/// </summary>
public interface IBaseGameHandler
{
    /// <summary>
    /// Handles the main game loop, processing triggered abilities and player actions asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public Task HandleAsync(CancellationToken cancellationToken = default);
}
