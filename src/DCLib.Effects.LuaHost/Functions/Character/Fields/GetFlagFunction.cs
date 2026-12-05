namespace DCLib.Effects.LuaHost.Functions.Character.Fields;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Functions.Flags;
using NuLua;

/// <summary>
/// <c>character:GetFlag(group)</c>: how many times the flag has been registered on the character without being reset. 0 means it is not set.
/// 0 is truthy in Lua, so test it with <c>character:GetFlag(group) &gt; 0</c>.
/// </summary>
internal sealed class GetFlagFunction : GetFlagFunctionBase
{
    private readonly ILuaConverter<GameCharacterId> characterConverter;

    public GetFlagFunction(
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<int> intConverter,
        IAbilityService abilityService)
        : base(intConverter, abilityService)
    {
        this.characterConverter = characterConverter;
    }

    protected override AbilityHandler ReadHandler(LuaValue source) => characterConverter.ConvertToEngine(source);
}
