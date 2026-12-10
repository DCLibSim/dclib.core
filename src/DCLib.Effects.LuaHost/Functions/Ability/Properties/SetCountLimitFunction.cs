namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using Converters.TypeConverters;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>ability:SetCountLimit({ count = ..., group = ..., reset = ..., set_id = ... })</c>: sets the activation count limit. nil removes it.</summary>
internal sealed class SetCountLimitFunction : ILuaFunction<SetCountLimitFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1, typeof(ILuaConverter<long>))] uint Count,
        [LuaFuncArgument(2, typeof(ILuaConverter<long>))] uint Group,
        [LuaFuncArgument(3, typeof(ILuaConverter<int>), Required = false)] AbilityCountResetType? ResetType,
        [LuaFuncArgument(4, Required = false)] string? SetId);

    public SetCountLimitFunction(
        ILuaFuncArgumentsReader argumentsReader,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.SetActivationLimit(request.AbilityId, new ActivationCountLimit(request.Count, request.Group, request.ResetType ?? AbilityCountResetType.Turn, request.SetId));
        return LuaValue.Nil;
    }
}
