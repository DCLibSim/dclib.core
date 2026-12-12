namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.DeclareAttack(attacker, target)</c>: declares an attack by <c>attacker</c> on <c>target</c>, which is either a character or a
/// player number. Returns whether the attack was declared.
/// </summary>
internal sealed class DeclareAttackFunction : IAsyncLuaFunction<DeclareAttackFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly IGameStateService gameStateService;

    public record Request(GameCharacterId Attacker, GameCharacterId? TargetCharacter, int TargetPlayer);

    public DeclareAttackFunction(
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
        var attacker = characterConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0));
        var target = GameFunctionHelpers.Arg(args, 1);
        // Characters are userdata and players are numbers.
        return target.Type is LuaValueType.UserData
            ? new Request(attacker, characterConverter.ConvertToEngine(target), default)
            : new Request(attacker, null, intConverter.ConvertToEngine(target));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        request.TargetCharacter is { } character
            ? await gameStateService.DeclareAttack(request.Attacker, character, cancellationToken)
            : await gameStateService.DeclareAttack(request.Attacker, (Player) request.TargetPlayer, cancellationToken);
}
