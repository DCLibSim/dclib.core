namespace DCLib.Effects.LuaHost.Functions.Character.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Functions.Flags;
using NuLua;

/// <summary>
/// <c>character:RegisterFlag(group [, reset])</c>: registers a flag on the character, the state an Event Hook records for other abilities to read.
/// <c>group</c> is the script's own flag id (a whole number, not negative). The optional <c>reset</c> is the event that clears the flag
/// (for example <c>RESET_END_OF_TURN</c>); without it the flag is never reset. Registering the same flag again adds one to its count.
/// A character and its card are different handlers: read the flag with <c>character:GetFlag(group)</c>.
/// </summary>
internal sealed class RegisterFlagFunction : RegisterFlagFunctionBase
{
    private readonly ILuaConverter<GameCharacterId> characterConverter;

    public RegisterFlagFunction(
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<int> intConverter,
        IAbilityService abilityService)
        : base(intConverter, abilityService)
    {
        this.characterConverter = characterConverter;
    }

    protected override AbilityHandler ReadHandler(LuaValue source) => characterConverter.ConvertToEngine(source);
}
