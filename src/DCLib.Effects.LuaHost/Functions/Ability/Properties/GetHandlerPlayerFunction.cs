namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>ability:GetHandlerPlayer()</c>: the player number of the player the ability is handled by, as <see cref="IAbilityService.GetHandlerPlayer"/> reports it.
/// </summary>
internal sealed class GetHandlerPlayerFunction : ILuaFunction<GetHandlerPlayerFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly IAbilityService abilityService;

    public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

    public GetHandlerPlayerFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityService = abilityService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => LuaValue.FromNumber((int) abilityService.GetHandlerPlayer(request.AbilityId));
}
