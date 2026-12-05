namespace DCLib.Effects.LuaHost.Functions.Game.Fields;

using Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using Flags;
using NuLua;

/// <summary>
/// <c>Game.GetFlag(player, group)</c>: how many times the flag has been registered on the player without being reset. 0 means it is not set.
/// 0 is truthy in Lua, so test it with <c>Game.GetFlag(player, group) &gt; 0</c>.
/// </summary>
internal sealed class GetFlagFunction : GetFlagFunctionBase
{
    private readonly ILuaConverter<int> playerConverter;

    public GetFlagFunction(ILuaConverter<int> intConverter, IAbilityService abilityService)
        : base(intConverter, abilityService)
    {
        playerConverter = intConverter;
    }

    protected override AbilityHandler ReadHandler(LuaValue source) => (Player) playerConverter.ConvertToEngine(source);
}
