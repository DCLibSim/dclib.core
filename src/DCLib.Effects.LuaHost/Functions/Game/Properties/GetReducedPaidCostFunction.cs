namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>Game.GetReducedPaidCost(trigger)</c>: how far the paid cost of the play being interrupted has come down so far, including what the earlier
/// window of the same play gave. <c>trigger</c> is the window that is open (<c>TRIGGER_PLAYED</c> or <c>TRIGGER_PLAYING_RULE</c>); outside it the result is 0.
/// </summary>
internal sealed class GetReducedPaidCostFunction : ILuaFunction<GetReducedPaidCostFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IGameStateService gameStateService;

    public record Request([LuaFuncArgument(0)] int Trigger);

    public GetReducedPaidCostFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => LuaValue.FromNumber(gameStateService.GetReducedPaidCost((TriggerEvent) request.Trigger));
}
