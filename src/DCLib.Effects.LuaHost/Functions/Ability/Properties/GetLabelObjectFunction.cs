namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>ability:GetLabelObject()</c>: the object the ability keeps track of. An ability, card or character ID, or nil.
/// </summary>
internal sealed class GetLabelObjectFunction : ILuaFunction<GetLabelObjectFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<LabelObject> labelObjectLuaConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetLabelObjectFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<LabelObject> labelObjectLuaConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.labelObjectLuaConverter = labelObjectLuaConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        labelObjectLuaConverter.ConvertToScript(abilityService.GetLabelObject(request.AbilityId));
}
