namespace DCLib.Effects.LuaHost.Functions.Ability.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>ability:HasKeywordAction(action)</c>: whether the ability <em>performs</em> every keyword action in <c>action</c>
/// (for example <c>KEYWORD_ACTION_RECOVER | KEYWORD_ACTION_DRAW</c>). Custom keyword actions are bits the engine does not name.
/// </summary>
internal sealed class HasKeywordActionFunction : ILuaFunction<HasKeywordActionFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request(
        [LuaFuncArgument(0)] AbilityId AbilityId,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] EffectKeyword KeywordAction);

    public HasKeywordActionFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => abilityService.HasKeywordAction(request.AbilityId, request.KeywordAction);
}
