namespace DCLib.Effects.LuaHost.Functions.Handler.Abilities;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>handler:HasKeyword(keyword)</c>: whether a character or card has any ability that is the keyword.
/// </summary>
internal sealed class HasKeywordFunction : ILuaFunction<HasKeywordFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityHandler Handler,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] AbilityKeyword Keyword);

    public HasKeywordFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => abilityService.GetAbilitiesForHandlerWithKeyword(request.Handler, request.Keyword).Any();
}
