namespace DCLib.Effects.LuaHost.Functions.Card.Fields;

using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Flags;
using NuLua;

/// <summary>
/// <c>card:GetFlag(group)</c>: how many times the flag has been registered on the card without being reset. 0 means it is not set.
/// 0 is truthy in Lua, so test it with <c>card:GetFlag(group) &gt; 0</c>.
/// </summary>
internal sealed class GetFlagFunction : GetFlagFunctionBase
{
    private readonly ILuaConverter<GameCardId> cardConverter;

    public GetFlagFunction(
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<int> intConverter,
        IAbilityService abilityService)
        : base(intConverter, abilityService)
    {
        this.cardConverter = cardConverter;
    }

    protected override AbilityHandler ReadHandler(LuaValue source) => cardConverter.ConvertToEngine(source);
}
