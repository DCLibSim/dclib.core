namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>Game.GetMemory(player)</c>: the player's memory from their own perspective (-10 to 10). Lua utilities build affordability checks on it.</summary>
internal sealed class GetMemoryFunction : ILuaFunction<GetMemoryFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IGameStateService gameStateService;

    public record Request([LuaFuncArgument(0)] int Player);

    public GetMemoryFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => LuaValue.FromNumber(gameStateService.GetMemory((Player) request.Player));
}
