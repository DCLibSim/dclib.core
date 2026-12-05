namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:GetSourceTraits()</c>: the source card or character's traits as numeric IDs.</summary>
internal sealed class GetSourceTraitsFunction : ILuaFunction<GetSourceTraitsFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaState state;
    private readonly ILuaConverter<int> intConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetSourceTraitsFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<int> intConverter,
        ILuaState state,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.state = state;
        this.intConverter = intConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        AbilityPropertyHelpers.ToLuaArray(state, intConverter, abilityService.GetSourceTraits(request.AbilityId).Select(AbilityPropertyHelpers.ToLuaNumber));
}
