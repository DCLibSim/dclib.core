namespace DCLib.Core.Rules.Repositories.GameStateChangeTracker;

using AbilityStateServices.AppliedEffect;

/// <summary>
/// Tracks whether any repository-backed game state has changed, without any knowledge of
/// what changed or why. Consumers (e.g. <see cref="IAppliedEffectService"/>) compare
/// their own last-seen <see cref="Version"/> against the current value to decide whether their
/// cached view of game state is still valid.
/// </summary>
/// <remarks>
/// This is deliberately the only thing this type knows how to do. It must not gain event semantics
/// (e.g. which <see cref="Abstractions.Types.TriggerEvent"/> occurred) — that knowledge belongs to the
/// game event dispatcher, not here. See docs/GameEventDispatcher-Design.md for the reasoning.
/// </remarks>
internal interface IGameStateChangeTracker
{
    /// <summary>
    /// A monotonically increasing counter. Any change means "something changed since you last read this" —
    /// consumers should never assume anything about the magnitude of the change from the delta.
    /// </summary>
    public int Version { get; }

    /// <summary>
    /// Signals that a repository write occurred. Should only ever be called by the tracked repository
    /// wrappers in this namespace — never by services, and never by repositories directly.
    /// </summary>
    public void MarkChanged();
}