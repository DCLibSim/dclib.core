namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.Unsuspend(characters)</c>: unsuspends a character or a CharacterGroup. Characters that are already unsuspended are left as they
/// are. Returns whether any character was unsuspended.
/// </summary>
internal sealed class UnsuspendFunction : IAsyncLuaFunction<UnsuspendFunction.Request>
{
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCharacterId> Characters);

    public UnsuspendFunction(
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter,
        IGameStateService gameStateService)
    {
        this.characterConverter = characterConverter;
        this.characterGroupConverter = characterGroupConverter;
        this.gameStateService = gameStateService;
    }

    // A single character is userdata, and anything else is a group.
    public Request Decode(LuaFuncArguments args)
    {
        var characters = GameFunctionHelpers.Arg(args, 0);
        return new Request(
            characters.Type is LuaValueType.UserData
                ? [characterConverter.ConvertToEngine(characters)]
                : characterGroupConverter.ConvertToEngine(characters));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        await gameStateService.Unsuspend(request.Characters, cancellationToken);
}
