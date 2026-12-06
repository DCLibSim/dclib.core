namespace DCLib.Effects.LuaHost.UnitTests;

using DCLib.Core.Rules.Abstractions.Models;
using Helpers;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// An app uses the Lua host only through <see cref="ILuaInterpreter"/>, one per game scope.
/// </summary>
public sealed class LuaInterpreterShould
{
    [Fact]
    public void BeResolvedOncePerScope()
    {
        var provider = LuaPuzzleMockCreator.Create().ServiceProvider;

        using var firstGame = provider.CreateScope();
        using var secondGame = provider.CreateScope();
        var first = firstGame.ServiceProvider.GetRequiredService<ILuaInterpreter>();

        Assert.Same(first, firstGame.ServiceProvider.GetRequiredService<ILuaInterpreter>());
        Assert.NotSame(first, secondGame.ServiceProvider.GetRequiredService<ILuaInterpreter>());
    }

    [Fact]
    public async Task ReportNoAbilitiesForACardWithoutAScript()
    {
        using var game = LuaPuzzleMockCreator.Create().ServiceProvider.CreateScope();
        var interpreter = game.ServiceProvider.GetRequiredService<ILuaInterpreter>();
        await interpreter.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), new Dictionary<string, string>());

        var registered = await interpreter.RegisterCardAbilitiesAsync(default(GameCardId), "NO-SCRIPT-1");

        Assert.False(registered);
    }

    [Fact]
    public async Task RefuseToBeInitialisedTwice()
    {
        using var game = LuaPuzzleMockCreator.Create().ServiceProvider.CreateScope();
        var interpreter = game.ServiceProvider.GetRequiredService<ILuaInterpreter>();
        var initialise = await EmbeddedScripts.ReadAsync("Initialise.lua");
        await interpreter.InitialiseAsync(initialise, new Dictionary<string, string>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => interpreter.InitialiseAsync(initialise, new Dictionary<string, string>()));
    }
}
