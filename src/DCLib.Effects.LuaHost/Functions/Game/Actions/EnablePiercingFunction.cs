namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>Game.EnablePiercing()</c>: applies &lt;Piercing&gt; to the attack in progress, so that it performs its security check before the
/// attack ends. Returns whether this call applied it.
/// </summary>
internal sealed class EnablePiercingFunction : ILuaFunction<EnablePiercingFunction.Request>
{
    private readonly IGameStateService gameStateService;

    public record Request;

    public EnablePiercingFunction(IGameStateService gameStateService)
    {
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => new();

    public LuaValue Handle(Request request) => gameStateService.EnablePiercing();
}
