namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>ability:GetHandler()</c>: the card, character or player the ability is handled by, as <see cref="IAbilityService.GetHandler"/> reports it.
/// </summary>
internal sealed class GetHandlerFunction : ILuaFunction<GetHandlerFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<AbilityHandler> handlerLuaConverter;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetHandlerFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<AbilityHandler> handlerLuaConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.handlerLuaConverter = handlerLuaConverter;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        abilityService.GetHandler(request.AbilityId) is { } handler
            ? handlerLuaConverter.ConvertToScript(handler)
            : LuaValue.Nil;
}
