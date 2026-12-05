namespace DCLib.Effects.LuaHost.Functions.Card.Actions;

using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Flags;
using NuLua;

/// <summary>
/// <c>card:RegisterFlag(group [, reset])</c>: registers a flag on the card, the state an Event Hook records for other abilities to read.
/// <c>group</c> is the script's own flag id (a whole number, not negative). The optional <c>reset</c> is the event that clears the flag
/// (for example <c>RESET_END_OF_TURN</c>); without it the flag is never reset. Registering the same flag again adds one to its count.
/// A card and its character are different handlers: read the flag with <c>card:GetFlag(group)</c>.
/// </summary>
internal sealed class RegisterFlagFunction : RegisterFlagFunctionBase
{
    private readonly ILuaConverter<GameCardId> cardConverter;

    public RegisterFlagFunction(
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<int> intConverter,
        IAbilityService abilityService)
        : base(intConverter, abilityService)
    {
        this.cardConverter = cardConverter;
    }

    protected override AbilityHandler ReadHandler(LuaValue source) => cardConverter.ConvertToEngine(source);
}
