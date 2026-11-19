namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Rules.Repositories.GameStateChangeTracker;

/// <summary>
/// <see cref="TrackedRepositoryProxy{TInterface}"/>: the reflection-based wrapper that every tracked repository is resolved through.
/// </summary>
/// <remarks>
/// Developer requirement (found 2026-11-19, when a registration error reached a test as a <see cref="System.Reflection.TargetInvocationException"/>):
/// the proxy is meant to be invisible. A call through it behaves exactly like a call to the repository, so an exception the repository throws
/// reaches the caller as that exception, and not wrapped in the reflection exception that <c>MethodInfo.Invoke</c> adds.
/// The tracker is told about a call that succeeded, and is not told about one that threw (nothing changed).
/// </remarks>
public sealed class TrackedRepositoryProxyShould
{
    [Fact]
    public void ThrowTheRepositoryExceptionAndNotAReflectionWrapper()
    {
        var proxy = TrackedRepositoryProxy<ISample>.Create(new Sample(), new FakeTracker());

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Fail());

        Assert.Equal("The repository refused.", exception.Message);
    }

    [Fact]
    public void KeepTheStackOfTheRepositoryExceptionAtTheRepository()
    {
        var proxy = TrackedRepositoryProxy<ISample>.Create(new Sample(), new FakeTracker());

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Fail());

        Assert.Contains(nameof(Sample.Fail), exception.StackTrace);
    }

    [Fact]
    public void ForwardTheResultOfASuccessfulCall()
    {
        var proxy = TrackedRepositoryProxy<ISample>.Create(new Sample(), new FakeTracker());

        Assert.Equal(7, proxy.Echo(7));
    }

    [Fact]
    public void ReportASuccessfulMutationToTheTracker()
    {
        var tracker = new FakeTracker();
        var proxy = TrackedRepositoryProxy<ISample>.Create(new Sample(), tracker);

        proxy.Echo(1);

        Assert.Equal(1, tracker.Version);
    }

    [Fact]
    public void NotReportACallThatThrewToTheTracker()
    {
        var tracker = new FakeTracker();
        var proxy = TrackedRepositoryProxy<ISample>.Create(new Sample(), tracker);

        Assert.Throws<InvalidOperationException>(() => proxy.Fail());

        Assert.Equal(0, tracker.Version);
    }

    public interface ISample
    {
        public int Echo(int value);

        public void Fail();
    }

    private sealed class Sample : ISample
    {
        public int Echo(int value) => value;

        public void Fail() => throw new InvalidOperationException("The repository refused.");
    }

    private sealed class FakeTracker : IGameStateChangeTracker
    {
        public int Version { get; private set; }

        public void MarkChanged() => Version++;
    }
}
