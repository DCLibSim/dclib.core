namespace DCLib.Effects.LuaHost.Functions.Ability.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>ability:IsKeyword(keyword)</c>: whether the ability <em>is</em> the keyword (for example <c>KEYWORD_BLOCKER</c>).
/// An ability is one keyword, so this is an exact match. Custom keywords are matched the same way.
/// </summary>
internal sealed class IsKeywordFunction : ILuaFunction<IsKeywordFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] AbilityKeyword Keyword);

    public IsKeywordFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => abilityService.IsKeyword(request.AbilityId, request.Keyword);
}
