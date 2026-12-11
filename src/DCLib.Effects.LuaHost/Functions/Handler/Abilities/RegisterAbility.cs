namespace DCLib.Effects.LuaHost.Functions.Handler.Abilities;

using Builder;
using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using NuLua;

internal sealed class RegisterAbility : ILuaFunction<RegisterAbility.Request>
{
    private readonly IAbilityService abilityService;
    private readonly ILuaFuncArgumentsReader argumentsReader;

    /// <summary>
    /// A decoded <c>GetFlag</c> call: the handler (a card, a character or a player) and the flag group.
    /// </summary>
    public record Request(
        [LuaFuncArgument(0, typeof(AbilityHandler))] AbilityHandler Handler,
        [LuaFuncArgument(1)] AbilityId AbilityId);

    public RegisterAbility(IAbilityService abilityService, ILuaFuncArgumentsReader argumentsReader)
    {
        this.abilityService = abilityService;
        this.argumentsReader = argumentsReader;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.RegisterAbility(request.AbilityId, request.Handler);
        return LuaValue.Nil;
    }
}