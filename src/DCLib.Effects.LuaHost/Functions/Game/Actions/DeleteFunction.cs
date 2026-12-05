namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.Delete(group, reason)</c>: deletes the characters in a CharacterGroup, including any interrupt windows,
/// and returns how many were deleted.
/// </summary>
internal sealed class DeleteFunction : IAsyncLuaFunction<DeleteFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<int> intConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        [LuaFuncArgument(0)] IReadOnlyList<GameCharacterId> Characters,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Reason Reason);

    public DeleteFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<int> intConverter,
        IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.intConverter = intConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        intConverter.ConvertToScript(
            await gameStateService.DeleteCharacters(request.Characters, request.Reason, cancellationToken));
}
