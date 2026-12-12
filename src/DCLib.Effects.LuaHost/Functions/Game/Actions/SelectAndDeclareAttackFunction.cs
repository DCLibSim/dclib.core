namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.SelectAndDeclareAttack(attacker, filter, canTargetPlayer, canTargetUnsuspended, ...)</c>: asks the attacker's controller what
/// to attack and declares it. <c>filter(character, ...)</c> limits the Digimon that can be chosen (a nil filter allows any), and any
/// arguments after <c>canTargetUnsuspended</c> are passed on to it. Returns whether an attack was declared.
/// </summary>
internal sealed class SelectAndDeclareAttackFunction : IAsyncLuaFunction<SelectAndDeclareAttackFunction.Request>
{
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        GameCharacterId Attacker,
        LuaFunction? Filter,
        bool CanTargetPlayer,
        bool CanTargetUnsuspended,
        LuaValue[] FilterArguments);

    public SelectAndDeclareAttackFunction(ILuaConverter<GameCharacterId> characterConverter, IGameStateService gameStateService)
    {
        this.characterConverter = characterConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        var filter = GameFunctionHelpers.Arg(args, 1);
        return new Request(
            characterConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0)),
            filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
            GameFunctionHelpers.IsTruthy(GameFunctionHelpers.Arg(args, 2)),
            GameFunctionHelpers.IsTruthy(GameFunctionHelpers.Arg(args, 3)),
            GameFunctionHelpers.ExtraArguments(args, 4));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        // The engine runs this filter before it first awaits, while the script is still inside this call.
        var filter = GameFunctionHelpers.CreateFilter(request.Filter, request.FilterArguments, characterConverter);

        return await gameStateService.SelectAndDeclareAttack(
            request.Attacker,
            filter,
            request.CanTargetPlayer,
            request.CanTargetUnsuspended,
            cancellationToken);
    }
}
