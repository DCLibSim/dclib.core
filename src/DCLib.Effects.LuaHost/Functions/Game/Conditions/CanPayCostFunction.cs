namespace DCLib.Effects.LuaHost.Functions.Game.Conditions;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>Game.CanPayCost(player, cost)</c>: whether the player can pay the memory cost, as the engine's own rule says
/// (<see cref="IGameStateService.CanPayCost"/>). Scripts use it instead of working the memory limit out themselves.
/// </summary>
internal sealed class CanPayCostFunction : ILuaFunction<CanPayCostFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IGameStateService gameStateService;

    public record Request([LuaFuncArgument(0)] int Player, [LuaFuncArgument(1)] int Cost);

    public CanPayCostFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => gameStateService.CanPayCost((Player) request.Player, request.Cost);
}
