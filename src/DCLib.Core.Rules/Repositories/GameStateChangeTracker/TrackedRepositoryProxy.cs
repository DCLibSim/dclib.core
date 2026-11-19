namespace DCLib.Core.Rules.Repositories.GameStateChangeTracker;

using System.Reflection;
using System.Runtime.ExceptionServices;

/// <summary>
/// A single generic wrapper that reports mutations on any repository interface to an
/// <see cref="IGameStateChangeTracker"/>, without needing a hand-written decorator per repository.
/// Methods annotated <see cref="MutatesGameState"/> are treated as reads and pass through untouched;
/// every other method is treated as a mutation.
/// </summary>
/// <remarks>
/// This is reflection-based (<see cref="DispatchProxy"/>), which trades a small per-call cost — an
/// interception hop plus an attribute-classification lookup — for not having to hand-write and
/// maintain one forwarding class per repository interface as the interfaces grow. The classification
/// lookup is cached per <see cref="MethodInfo"/> so it's paid once per distinct method, not once per call.
/// </remarks>
/// <typeparam name="TInterface">The repository interface being wrapped. Must be an interface type.</typeparam>
internal class TrackedRepositoryProxy<TInterface> : DispatchProxy
    where TInterface : class
{
    // Shared across every proxy instance of this TInterface — classification is a property of the
    // method, not of any particular wrapped repository, so there's no reason to repeat it per instance.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<MethodInfo, bool> IsMutatingCache = new();
 
    private TInterface target = null!;
    private IGameStateChangeTracker tracker = null!;
 
    /// <summary>
    /// Creates a proxy implementing <typeparamref name="TInterface"/> that forwards every call to
    /// <paramref name="target"/> and reports mutating calls to <paramref name="tracker"/>.
    /// </summary>
    public static TInterface Create(TInterface target, IGameStateChangeTracker tracker)
    {
        var proxy = Create<TInterface, TrackedRepositoryProxy<TInterface>>();
        var self = (TrackedRepositoryProxy<TInterface>)(object)proxy;
        self.target = target;
        self.tracker = tracker;
        return proxy;
    }
 
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
 
        object? result;
        try
        {
            result = targetMethod.Invoke(target, args);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            // MethodInfo.Invoke wraps whatever the repository throws. The proxy is meant to be invisible, so hand the caller the real
            // exception, with its original stack, instead of a reflection wrapper that hides it.
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
 
        var isMutating = IsMutatingCache.GetOrAdd(
            targetMethod,
            static method => method.IsDefined(typeof(MutatesGameState), inherit: false));
 
        if (isMutating)
        {
            tracker.MarkChanged();
        }
 
        return result;
    }
}