namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>Game.Suspend(character)</c>: suspends the character and raises the Suspended event, so it can be done as part of an effect's operation.
/// Returns whether it was suspended (false if it already was).
/// </summary>
internal sealed class SuspendFunction : IAsyncLuaFunction<SuspendFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IGameStateService gameStateService;

    public record Request([LuaFuncArgument(0)] GameCharacterId Character);

    public SuspendFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        await gameStateService.Suspend([request.Character], cancellationToken) > 0;
}
