namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:GetTargetRange()</c>: where the ability looks for targets, <c>{ ownLocation, opponentLocation }</c>.</summary>
internal sealed class GetTargetRangeFunction : ILuaFunction<GetTargetRangeFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<TargetRange> targetRangeLuaConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetTargetRangeFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<TargetRange> targetRangeLuaConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.targetRangeLuaConverter = targetRangeLuaConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        var (owner, opponent) = abilityService.GetTargetLocation(request.AbilityId);
        return targetRangeLuaConverter.ConvertToScript(new TargetRange(owner, opponent));
    }
}
