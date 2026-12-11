namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.SelectAbility(player, abilities, min, max)</c>: asks <c>player</c> to choose between <c>min</c> and <c>max</c> of the abilities, and
/// returns the chosen ones as a plain Lua array. When exactly as many abilities as <c>min</c> can be chosen, they are all returned without asking.
/// Any further arguments are ignored, so a script can pass a trailing <c>nil</c>.
/// </summary>
internal sealed class SelectAbilityFunction : IAsyncLuaFunction<SelectAbilityFunction.Request>
{
    private readonly ILuaConverter<IReadOnlyList<AbilityId>> abilityGroupConverter;
    private readonly ILuaConverter<int> intConverter;
    private readonly IGameStateService gameStateService;

    public record Request(int Player, IReadOnlyList<AbilityId> Abilities, int Min, int Max);

    public SelectAbilityFunction(
        ILuaConverter<IReadOnlyList<AbilityId>> abilityGroupConverter,
        ILuaConverter<int> intConverter,
        IGameStateService gameStateService)
    {
        this.abilityGroupConverter = abilityGroupConverter;
        this.intConverter = intConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => new(
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0)),
        abilityGroupConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 2)),
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)));

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var selected = await gameStateService.SelectAbility(
            (Player) request.Player,
            request.Abilities,
            request.Min,
            request.Max,
            cancellationToken);
        return abilityGroupConverter.ConvertToScript(selected);
    }
}
