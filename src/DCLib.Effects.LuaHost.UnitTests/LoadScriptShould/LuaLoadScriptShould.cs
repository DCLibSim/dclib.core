namespace DCLib.Effects.LuaHost.UnitTests.LoadScriptShould;

using Builder;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using Xunit;

/// <summary>
/// Game.LoadScript reads another Lua script through the host's <see cref="ILuaScriptSource"/>. Initialise.lua runs first and can load
/// the scripts it needs, and a loaded script can load more. The scripts here are small inline snippets served by a stub source.
/// </summary>
public class LuaLoadScriptShould
{
    [Fact]
    public async Task LoadAScriptThatTheInitialiseScriptAsksFor()
    {
        var source = new StubScriptSource { ["Utility.lua"] = "UTILITY_LOADED = true" };

        var setup = await InitialiseAsync(source, "Game.LoadScript('Utility.lua')");

        Assert.True(GlobalIsTrue(setup, "UTILITY_LOADED"));
    }

    [Fact]
    public async Task LoadAScriptFromWithinALoadedScript()
    {
        var source = new StubScriptSource
        {
            ["First.lua"] = "Game.LoadScript('procedures/Second.lua')",
            ["procedures/Second.lua"] = "SECOND_LOADED = true",
        };

        var setup = await InitialiseAsync(source, "Game.LoadScript('First.lua')");

        Assert.True(GlobalIsTrue(setup, "SECOND_LOADED"));
    }

    [Fact]
    public async Task WaitForASourceThatReadsAsynchronously()
    {
        var source = new StubScriptSource { Delay = TimeSpan.FromMilliseconds(20), ["Slow.lua"] = "SLOW_LOADED = true" };

        var setup = await InitialiseAsync(source, "Game.LoadScript('Slow.lua')\nSAW_SLOW_LOADED = SLOW_LOADED");

        // The line after the call only sees the global if the script waited for the load to finish.
        Assert.True(GlobalIsTrue(setup, "SAW_SLOW_LOADED"));
    }

    [Fact]
    public async Task LoadEachScriptOnlyOnce()
    {
        var source = new StubScriptSource { ["Counter.lua"] = "LOAD_COUNT = (LOAD_COUNT or 0) + 1" };

        var setup = await InitialiseAsync(
            source,
            "FIRST = Game.LoadScript('Counter.lua')\nSECOND = Game.LoadScript('Counter.lua')");

        Assert.True(GlobalIsTrue(setup, "FIRST"));
        Assert.True(GlobalIsTrue(setup, "SECOND == false"));
        Assert.True(GlobalIsTrue(setup, "LOAD_COUNT == 1"));
        Assert.Equal(["Counter.lua"], source.Reads);
    }

    [Fact]
    public async Task NotLoopWhenTwoScriptsLoadEachOther()
    {
        var source = new StubScriptSource
        {
            ["A.lua"] = "A_LOADED = true\nGame.LoadScript('B.lua')",
            ["B.lua"] = "B_LOADED = true\nGame.LoadScript('A.lua')",
        };

        var setup = await InitialiseAsync(source, "Game.LoadScript('A.lua')");

        Assert.True(GlobalIsTrue(setup, "A_LOADED and B_LOADED"));
    }

    [Fact]
    public async Task FailNamingTheScriptWhenTheSourceHasNone()
    {
        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            InitialiseAsync(new StubScriptSource(), "Game.LoadScript('Missing.lua')"));

        Assert.Contains("Missing.lua", exception.ToString());
    }

    [Theory]
    [InlineData("../Secrets.lua")]
    [InlineData("a/../../Secrets.lua")]
    [InlineData("/etc/Secrets.lua")]
    [InlineData("C:/Secrets.lua")]
    [InlineData("folder\\Secrets.lua")]
    [InlineData("")]
    public async Task RejectANameThatIsNotARelativeScriptName(string name)
    {
        var source = new StubScriptSource { [name] = "SHOULD_NOT_RUN = true" };

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            InitialiseAsync(source, $"Game.LoadScript('{name.Replace("\\", "\\\\")}')"));

        Assert.Contains(nameof(InvalidLuaScriptNameException), exception.ToString());
        Assert.Empty(source.Reads);
    }

    private static async Task<LuaPuzzleMockCreator> InitialiseAsync(StubScriptSource source, string initialiseScript)
    {
        var setup = LuaPuzzleMockCreator.Create(services => services.AddSingleton<ILuaScriptSource>(source));
        await setup.LuaScriptRuntime.InitialiseAsync(initialiseScript, new Dictionary<string, string>());
        return setup;
    }

    // Evaluates a Lua expression against the built state.
    private static bool GlobalIsTrue(LuaPuzzleMockCreator setup, string expression)
    {
        var state = setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!;
        return state.DoString($"return ({expression}) and true or false")[0].Read<bool>();
    }

    private sealed class StubScriptSource : ILuaScriptSource
    {
        private readonly Dictionary<string, string> scripts = new(StringComparer.Ordinal);
        private readonly List<string> reads = [];

        public TimeSpan Delay { get; init; }

        public IReadOnlyList<string> Reads => reads;

        public string this[string name]
        {
            set => scripts[name] = value;
        }

        public async ValueTask<string?> ReadAsync(string name, CancellationToken cancellationToken = default)
        {
            reads.Add(name);
            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancellationToken);
            }

            return scripts.GetValueOrDefault(name);
        }
    }
}
