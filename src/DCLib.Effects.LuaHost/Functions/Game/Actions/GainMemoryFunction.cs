namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>Game.GainMemory(player, amount)</c>: <c>player</c> gains <c>amount</c> memory, from their own perspective. A negative amount is memory lost
/// ("you lose 2 memory" is <c>Game.GainMemory(player, -2)</c>). Memory stays between -10 and 10, so the change can be smaller than asked.
/// A third argument, the reason (for example <c>REASON_EFFECT</c>), is accepted so scripts can state it, but the engine does not use it yet.
/// Returns how much the memory actually changed.
/// </summary>
internal sealed class GainMemoryFunction : ILuaFunction<GainMemoryFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IGameStateService gameStateService;

    public record Request(
        [LuaFuncArgument(0)] int Player,
        [LuaFuncArgument(1)] int Amount);

    public GainMemoryFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        LuaValue.FromNumber(gameStateService.GainMemory((Player) request.Player, request.Amount));
}
