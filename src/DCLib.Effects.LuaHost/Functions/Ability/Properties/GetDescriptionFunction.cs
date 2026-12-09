namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:GetDescription()</c>: the description <c>{ set_id = ..., value = ... }</c>, or nil if it has none.</summary>
internal sealed class GetDescriptionFunction : ILuaFunction<GetDescriptionFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<StringIdentifier> descriptionLuaConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetDescriptionFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<StringIdentifier> descriptionLuaConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.descriptionLuaConverter = descriptionLuaConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        abilityService.GetDescription(request.AbilityId) is { } description
            ? descriptionLuaConverter.ConvertToScript(description)
            : LuaValue.Nil;
}
