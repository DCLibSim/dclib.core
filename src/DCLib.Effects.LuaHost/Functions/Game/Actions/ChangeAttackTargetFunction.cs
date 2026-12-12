namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.ChangeAttackTarget(target)</c>: changes the target of the attack in progress to <c>target</c>, which is either a character or a
/// player number. Returns whether the target was changed.
/// </summary>
internal sealed class ChangeAttackTargetFunction : ILuaFunction<ChangeAttackTargetFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly IGameStateService gameStateService;

    public record Request(GameCharacterId? TargetCharacter, int TargetPlayer);

    public ChangeAttackTargetFunction(
        ILuaConverter<int> intConverter,
        ILuaConverter<GameCharacterId> characterConverter,
        IGameStateService gameStateService)
    {
        this.intConverter = intConverter;
        this.characterConverter = characterConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        var target = GameFunctionHelpers.Arg(args, 0);
        // Characters are userdata and players are numbers.
        return target.Type is LuaValueType.UserData
            ? new Request(characterConverter.ConvertToEngine(target), default)
            : new Request(null, intConverter.ConvertToEngine(target));
    }

    public LuaValue Handle(Request request) =>
        request.TargetCharacter is { } character
            ? gameStateService.ChangeAttackTarget(character)
            : gameStateService.ChangeAttackTarget((Player) request.TargetPlayer);
}
