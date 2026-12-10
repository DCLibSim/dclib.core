namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>ability:GetTargetRange()</c>: where the ability looks for targets, <c>{ ownLocation, opponentLocation }</c>.</summary>
internal sealed class GetTargetRangeFunction : ILuaTupleFunction<GetTargetRangeFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetTargetRangeFunction(
        ILuaFuncArgumentsReader argumentsReader,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue[] Handle(Request request)
    {
        var (owner, opponent) = abilityService.GetTargetLocation(request.AbilityId);
        return [LuaValue.FromNumber((int) owner), LuaValue.FromNumber((int) opponent)];
    }
}
