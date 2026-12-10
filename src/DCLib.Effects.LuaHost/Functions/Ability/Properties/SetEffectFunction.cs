namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:SetEffect(value)</c>: sets the applied effect a continuous ability produces (<c>EFFECT_*</c>).</summary>
internal sealed class SetEffectFunction : ILuaFunction<SetEffectFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] AppliedEffect Value);

    public SetEffectFunction(
        ILuaFuncArgumentsReader argumentsReader,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.SetEffect(request.AbilityId, request.Value);
        return LuaValue.Nil;
    }
}
