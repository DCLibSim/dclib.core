namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary><c>ability:GetOriginalSource()</c>: the card whose text started the chain of abilities that created this one.</summary>
internal sealed class GetOriginalSourceFunction : ILuaFunction<GetOriginalSourceFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<GameCardId> cardLuaConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetOriginalSourceFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<GameCardId> cardLuaConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.cardLuaConverter = cardLuaConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => cardLuaConverter.ConvertToScript(abilityService.GetOriginalSource(request.AbilityId));
}
