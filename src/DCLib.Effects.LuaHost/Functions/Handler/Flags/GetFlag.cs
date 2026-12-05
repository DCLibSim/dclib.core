namespace DCLib.Effects.LuaHost.Functions.Handler.Flags;

using Converters.ParameterConverters;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// The <c>GetFlag</c> function of the Card, Character and Game tables. See <see cref="RegisterFlag"/>.
/// </summary>
internal sealed class GetFlag : ILuaFunction<GetFlag.Request>
{
    private readonly IAbilityService abilityService;
    private readonly ILuaFuncArgumentsReader argumentsReader;
    
    /// <summary>
    /// A decoded <c>GetFlag</c> call: the handler (a card, a character or a player) and the flag group.
    /// </summary>
    public record Request(
        [LuaFuncArgument(0, typeof(AbilityHandler))] AbilityHandler Handler,
        [LuaFuncArgument(1, typeof(int))] uint Group);

    public GetFlag(IAbilityService abilityService, ILuaFuncArgumentsReader argumentsReader)
    {
        this.abilityService = abilityService;
        this.argumentsReader = argumentsReader;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        abilityService.GetFlag(request.Handler, request.Group);
}
