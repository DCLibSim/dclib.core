namespace DCLib.Effects.LuaHost.UnitTests.LoadScriptShould;

using Builder;
using Exceptions;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using Xunit;

/// <summary>
/// Game.LoadScript reads another Lua script through the host's <see cref="ILuaScriptSource"/>, which <see cref="LuaPuzzleMockCreator"/> provides
/// from TestScripts. The tests use the real scripts and no dedicated ones: Initialise.lua loads Constants.lua, Digivolve.lua and
/// DnaDigivolve.lua, and BlastDnaDigivolve.lua loads Digivolve.lua and DnaDigivolve.lua when they are not loaded yet, which is the chain
/// of loads that these tests cover.
/// </summary>
public class LuaLoadScriptShould
{
    [Fact]
    public async Task LoadAScriptThatTheInitialiseScriptAsksFor()
    {
        var setup = LuaPuzzleMockCreator.Create();

        await InitialiseAsync(setup, "Game.LoadScript('Constants.lua')");

        Assert.True(GlobalIsTrue(setup, "COLOUR_RED == 1 and LOCATION_FIELD == (LOCATION_BREEDING_AREA | LOCATION_BATTLE_AREA)"));
    }

    [Fact]
    public async Task LoadEveryScriptTheTestInitialiseScriptLoads()
    {
        var setup = LuaPuzzleMockCreator.Create();

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), new Dictionary<string, string>());

        Assert.Equal(["Constants.lua", "Digivolve.lua", "DnaDigivolve.lua"], setup.ScriptSource.Reads);
        Assert.True(GlobalIsTrue(setup, "COLOUR_RED == 1 and type(Digivolve.Register) == 'function' and type(Digivolve.Operation) == 'function' and type(DnaDigivolve.Register) == 'function'"));
    }

    [Fact]
    public async Task LoadTheScriptsABlastDnaScriptNeeds()
    {
        var setup = LuaPuzzleMockCreator.Create();

        // BlastDnaDigivolve.lua loads Digivolve.lua and DnaDigivolve.lua itself, so loading only it brings all three in.
        // DnaDigivolve.lua sees that Digivolve is already defined, so Digivolve.lua is read only once.
        await InitialiseAsync(setup, "Game.LoadScript('BlastDnaDigivolve.lua')");

        Assert.Equal(["BlastDnaDigivolve.lua", "Digivolve.lua", "DnaDigivolve.lua"], setup.ScriptSource.Reads);
        Assert.True(GlobalIsTrue(setup, "BlastDnaDigivolve ~= nil and type(Digivolve.Register) == 'function' and type(DnaDigivolve.Register) == 'function'"));
    }

    [Fact]
    public async Task NotReadTheScriptsABlastDnaScriptNeedsWhenTheyAreAlreadyLoaded()
    {
        var setup = LuaPuzzleMockCreator.Create();

        await InitialiseAsync(setup, "Game.LoadScript('DnaDigivolve.lua')\nGame.LoadScript('BlastDnaDigivolve.lua')");

        // DnaDigivolve.lua brings in Digivolve.lua, and neither is read again for BlastDnaDigivolve.lua.
        Assert.Equal(["DnaDigivolve.lua", "Digivolve.lua", "BlastDnaDigivolve.lua"], setup.ScriptSource.Reads);
    }

    [Fact]
    public async Task WaitForTheScriptToFinishLoading()
    {
        var setup = LuaPuzzleMockCreator.Create();

        await InitialiseAsync(setup, "Game.LoadScript('Constants.lua')\nSAW_RED = COLOUR_RED");

        // The line after the call only sees the constant if the script waited for the (asynchronous) read and run to finish.
        Assert.True(GlobalIsTrue(setup, "SAW_RED == 1"));
    }

    [Fact]
    public async Task LoadEachScriptOnlyOnce()
    {
        var setup = LuaPuzzleMockCreator.Create();

        await InitialiseAsync(
            setup,
            "FIRST = Game.LoadScript('Constants.lua')\nSECOND = Game.LoadScript('Constants.lua')");

        Assert.True(GlobalIsTrue(setup, "FIRST"));
        Assert.True(GlobalIsTrue(setup, "SECOND == false"));
        Assert.Equal(["Constants.lua"], setup.ScriptSource.Reads);
    }

    [Fact]
    public async Task NotReadAScriptAgainWhenALoadedScriptAsksForOneThatIsAlreadyLoaded()
    {
        var setup = LuaPuzzleMockCreator.Create();

        // Constants.lua is already loaded when Digivolve.lua asks for it, so the source is not asked a second time.
        await InitialiseAsync(setup, "Game.LoadScript('Constants.lua')\nGame.LoadScript('Digivolve.lua')");

        Assert.Equal(["Constants.lua", "Digivolve.lua", "DnaDigivolve.lua"], setup.ScriptSource.Reads);
    }

    [Fact]
    public async Task FailNamingTheScriptWhenTheSourceHasNone()
    {
        var setup = LuaPuzzleMockCreator.Create();

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            InitialiseAsync(setup, "Game.LoadScript('Missing.lua')"));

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
        var setup = LuaPuzzleMockCreator.Create();

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            InitialiseAsync(setup, $"Game.LoadScript('{name.Replace("\\", "\\\\")}')"));

        Assert.Contains(nameof(InvalidLuaScriptNameException), exception.ToString());
        Assert.Empty(setup.ScriptSource.Reads);
    }

    private static Task InitialiseAsync(LuaPuzzleMockCreator setup, string initialiseScript) =>
        setup.LuaScriptRuntime.InitialiseAsync(initialiseScript, new Dictionary<string, string>());

    // Evaluates a Lua expression against the built state.
    private static bool GlobalIsTrue(LuaPuzzleMockCreator setup, string expression)
    {
        var state = setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!;
        return state.DoString($"return ({expression}) and true or false")[0].Read<bool>();
    }
}
