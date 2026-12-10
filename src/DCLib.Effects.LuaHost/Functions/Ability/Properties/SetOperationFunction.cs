namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>ability:SetOperation(func)</c>: sets the operation that runs when the ability is activated.</summary>
internal sealed class SetOperationFunction : ILuaFunction<SetOperationFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1)] OperationFunc Func);

    public SetOperationFunction(
        ILuaFuncArgumentsReader argumentsReader,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.SetOperation(request.AbilityId, request.Func);
        return LuaValue.Nil;
    }
}
