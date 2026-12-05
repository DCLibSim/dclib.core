namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:GetSourceLevel()</c>: the source level, or nil if it has no level.</summary>
internal sealed class GetSourceLevelFunction : ILuaFunction<GetSourceLevelFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<int> intConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetSourceLevelFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<int> intConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.intConverter = intConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        abilityService.GetSourceLevel(request.AbilityId) is { } level
            ? intConverter.ConvertToScript(level)
            : LuaValue.Nil;
}
