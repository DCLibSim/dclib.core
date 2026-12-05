namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>Game.ReducePaidCost(trigger, amount)</c>: reduces the paid memory cost of the play being interrupted. <c>trigger</c> is the window that is open
/// (<c>TRIGGER_PLAYED</c> or <c>TRIGGER_PLAYING_RULE</c>). Returns whether the cost was reduced, which is false outside that window.
/// </summary>
internal sealed class ReducePaidCostFunction : ILuaFunction<ReducePaidCostFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IGameStateService gameStateService;

    public record Request([LuaFuncArgument(0)] int Trigger, [LuaFuncArgument(1)] int Amount);

    public ReducePaidCostFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => gameStateService.ReducePaidCost((TriggerEvent) request.Trigger, request.Amount);
}
