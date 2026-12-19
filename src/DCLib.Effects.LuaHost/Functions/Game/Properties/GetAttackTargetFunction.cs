namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>Game.GetAttackTarget()</c>: the character being attacked. Nil when a player is attacked or no attack is in progress.
/// </summary>
internal sealed class GetAttackTargetFunction : ILuaFunction<GetAttackTargetFunction.Request>
{
    private readonly IGameStateService gameStateService;
    private readonly ILuaConverter<GameCharacterId> characterConverter;

    public record Request;

    public GetAttackTargetFunction(IGameStateService gameStateService, ILuaConverter<GameCharacterId> characterConverter)
    {
        this.gameStateService = gameStateService;
        this.characterConverter = characterConverter;
    }

    public Request Decode(LuaFuncArguments args) => new();

    public LuaValue Handle(Request request) =>
        gameStateService.GetAttackTarget() is { } target ? characterConverter.ConvertToScript(target) : LuaValue.Nil;
}
