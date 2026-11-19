namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Rules.Repositories.GameStateChangeTracker;

/// <summary>
/// <see cref="TrackedRepositoryProxy{TInterface}"/>: the reflection-based wrapper that every tracked repository is resolved through.
/// </summary>
/// <remarks>
/// Developer requirement (found 2026-11-19, when a registration error reached a test as a <see cref="System.Reflection.TargetInvocationException"/>):
/// the proxy is meant to be invisible. A call through it behaves exactly like a call to the repository, so an exception the repository throws
/// reaches the caller as that exception, and not wrapped in the reflection exception that <c>MethodInfo.Invoke</c> adds.
/// The tracker is told about a successful call to a method marked <see cref="MutatesGameState"/>, and is not told about a read (an unmarked method) or
/// about a call that threw (nothing changed). (The doc comments on the attribute and the proxy say the opposite default, but the code and the
/// repository interfaces that use the attribute (game state and game field) mark the methods that mutate, so that is the rule tested here.)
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
    public void NotReportAReadToTheTracker()
    {
        var tracker = new FakeTracker();
        var proxy = TrackedRepositoryProxy<ISample>.Create(new Sample(), tracker);

        Assert.Equal(3, proxy.Peek(3));

        Assert.Equal(0, tracker.Version);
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
        [MutatesGameState]
        public int Echo(int value);

        public int Peek(int value);

        [MutatesGameState]
        public void Fail();
    }

    private sealed class Sample : ISample
    {
        public int Echo(int value) => value;

        public int Peek(int value) => value;

        public void Fail() => throw new InvalidOperationException("The repository refused.");
    }

    private sealed class FakeTracker : IGameStateChangeTracker
    {
        public int Version { get; private set; }

        public void MarkChanged() => Version++;
    }
}
