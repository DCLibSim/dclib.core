namespace DCLib.Effects.LuaHost.Functions.Game.Conditions;

using Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.IsHasAbilitiesWithKeywordAction(handler, action)</c>: whether the handler (a character, or a card) has any ability that <em>performs</em> every
/// keyword action in <c>action</c>. Not filtered by location.
/// </summary>
internal sealed class IsHasAbilitiesWithKeywordActionFunction : ILuaFunction<IsHasAbilitiesWithKeywordActionFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityHandler Handler,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] EffectKeyword KeywordAction);

    public IsHasAbilitiesWithKeywordActionFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        abilityService.GetAbilitiesForHandlerWithKeywordAction(request.Handler, request.KeywordAction).Count > 0;
}
