namespace DCLib.Core.Rules.Repositories.GameStateChangeTracker;

/// <summary>
/// Marks a repository interface method as read-only. <see cref="TrackedRepositoryProxy{TInterface}"/>
/// treats any method WITHOUT this attribute as a mutation and reports it to the
/// <see cref="IGameStateChangeTracker"/> it wraps.
/// </summary>
/// <remarks>
/// The default (unmarked) is "mutating" deliberately — an unclassified method that's actually a read
/// only costs an extra, harmless recompute downstream. An unclassified method that's actually a write,
/// under the opposite default, would silently reintroduce the exact staleness bug this whole mechanism
/// exists to prevent. When in doubt, leave it unmarked.
/// </remarks>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class MutatesGameState : Attribute;