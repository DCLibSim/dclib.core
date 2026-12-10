namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:GetTrigger()</c>: the event the ability reacts to (<c>TRIGGER_*</c>).</summary>
internal sealed class GetTriggerFunction : ILuaFunction<GetTriggerFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<int> intConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetTriggerFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<int> intConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.intConverter = intConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => intConverter.ConvertToScript((int) abilityService.GetEvent(request.AbilityId));
}
