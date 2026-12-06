namespace DCLib.Effects.LuaHost.Functions.Handler.Flags;

using Builder;
using Converters.ParameterConverters;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Types;
using NuLua;

/// <summary>
/// The <c>RegisterFlag</c> function of the Card, Character and Game tables. Each table says which kind of handler its first argument is
/// (<see cref="AbilityHandler"/>), so <c>card:RegisterFlag(...)</c> rejects a character, and <c>Game.RegisterFlag(...)</c> takes a player number.
/// The reset is optional (<see cref="ResetEvent.None"/> when omitted), so its argument is declared <c>Required = false</c>.
/// </summary>
internal class RegisterFlag : ILuaFunction<RegisterFlag.Request>
{
    private readonly IAbilityService abilityService;
    private readonly ILuaFuncArgumentsReader argumentsReader;

    /// <summary>
    /// A decoded <c>RegisterFlag</c> call: the handler (a card, a character or a player), the flag group, and the event that clears it.
    /// </summary>
    public record Request(
        [LuaFuncArgument(0, typeof(AbilityHandler))] AbilityHandler Handler,
        [LuaFuncArgument(1, typeof(int))] uint Group,
        [LuaFuncArgument(2, typeof(int), Required = false)] ResetEvent Reset);

    public RegisterFlag(IAbilityService abilityService, ILuaFuncArgumentsReader argumentsReader)
    {
        this.abilityService = abilityService;
        this.argumentsReader = argumentsReader;
    }
    
    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        abilityService.RegisterFlag(request.Handler, request.Group, request.Reset);
        return LuaValue.Nil;
    }
}