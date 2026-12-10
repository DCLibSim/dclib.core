namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>ability:SetTargetRange({ ownLocation, opponentLocation })</c>: sets where the ability looks for targets.</summary>
internal sealed class SetTargetRangeFunction : ILuaFunction<SetTargetRangeFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1, typeof(int))] Location playerRange,
        [LuaFuncArgument(2, typeof(int))] Location opponentRange);

    public SetTargetRangeFunction(
        ILuaFuncArgumentsReader argumentsReader,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.SetTargetLocation(request.AbilityId, request.playerRange, request.opponentRange);
        return LuaValue.Nil;
    }
}
