namespace DCLib.Effects.LuaHost.Functions.Ability.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>ability:HasTiming(timing)</c>: whether the ability has the timing (for example <c>TIMING_ALLTURNS</c>). An ability has one
/// timing, so this is an exact match, and <c>TIMING_NONE</c> never matches. Custom timings are matched the same way.
/// </summary>
internal sealed class HasTimingFunction : ILuaFunction<HasTimingFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Timing Timing);

    public HasTimingFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => abilityService.HasTiming(request.AbilityId, request.Timing);
}
