namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>ability:SetMandatoryWhen(func)</c>: sets the function that makes an optional ability mandatory when it returns true.</summary>
internal sealed class SetMandatoryWhenFunction : ILuaFunction<SetMandatoryWhenFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1)] ConditionFunc Func);

    public SetMandatoryWhenFunction(
        ILuaFuncArgumentsReader argumentsReader,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.SetMandatoryWhen(request.AbilityId, request.Func);
        return LuaValue.Nil;
    }
}
