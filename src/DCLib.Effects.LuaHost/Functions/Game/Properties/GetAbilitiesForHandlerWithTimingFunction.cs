namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.GetAbilitiesForHandlerWithTiming(handler, timing)</c>: the handler's abilities (a character, or a card) that have the timing, including
/// abilities from its other cards, as a plain Lua array of abilities. Not filtered by location.
/// </summary>
internal sealed class GetAbilitiesForHandlerWithTimingFunction : ILuaFunction<GetAbilitiesForHandlerWithTimingFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<IReadOnlyList<AbilityId>> groupConverter;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityHandler Handler,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Timing Timing);

    public GetAbilitiesForHandlerWithTimingFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<IReadOnlyList<AbilityId>> groupConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.groupConverter = groupConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        groupConverter.ConvertToScript(abilityService.GetAbilitiesForHandlerWithTiming(request.Handler, request.Timing));
}
