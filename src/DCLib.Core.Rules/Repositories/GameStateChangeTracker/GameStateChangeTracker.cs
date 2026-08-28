namespace DCLib.Core.Rules.Repositories.GameStateChangeTracker;

/// <inheritdoc cref="IGameStateChangeTracker"/>
internal sealed class GameStateChangeTracker : IGameStateChangeTracker
{
    private int version;

    public int Version => version;

    public void MarkChanged() => Interlocked.Increment(ref version);
}