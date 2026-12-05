namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using Flags;
using NuLua;

/// <summary>
/// <c>Game.RegisterFlag(player, group [, reset])</c>: registers a flag on a player (0 is the player who started the game, 1 their opponent),
/// for state that belongs to the player rather than to a card, such as "a Digimon was deleted this turn". <c>group</c> is the script's own flag id
/// (a whole number, not negative). The optional <c>reset</c> is the event that clears the flag (for example <c>RESET_END_OF_TURN</c>);
/// without it the flag is never reset. Registering the same flag again adds one to its count. Read it with <c>Game.GetFlag(player, group)</c>.
/// </summary>
internal sealed class RegisterFlagFunction : RegisterFlagFunctionBase
{
    private readonly ILuaConverter<int> playerConverter;

    public RegisterFlagFunction(ILuaConverter<int> intConverter, IAbilityService abilityService)
        : base(intConverter, abilityService)
    {
        playerConverter = intConverter;
    }

    protected override AbilityHandler ReadHandler(LuaValue source) => (Player) playerConverter.ConvertToEngine(source);
}
