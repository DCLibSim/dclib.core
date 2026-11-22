namespace DCLib.Effects.LuaHost.Functions.Flags;

using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>A decoded <c>RegisterFlag</c> call: the handler (a card, a character or a player), the flag group, and the event that clears it.</summary>
internal sealed record RegisterFlagRequest(AbilityHandler Handler, uint Group, ResetEvent Reset);

/// <summary>A decoded <c>GetFlag</c> call: the handler (a card, a character or a player) and the flag group.</summary>
internal sealed record GetFlagRequest(AbilityHandler Handler, uint Group);

internal static class LuaFlags
{
    // LuaFuncArguments throws past its length, so a missing trailing argument reads as nil.
    public static LuaValue Arg(LuaFuncArguments args, int index) => index < args.Length ? args[index] : LuaValue.Nil;

    // A flag group is a whole number that is not negative.
    public static uint ReadGroup(ILuaConverter<int> intConverter, LuaValue source)
    {
        var group = intConverter.ConvertToEngine(source);
        return group >= 0
            ? (uint) group
            : throw new InvalidLuaDataTypeException<uint>($"A flag group must not be negative, but it was {group}.");
    }

    // The reset is optional: nil means the flag is never reset.
    public static ResetEvent ReadReset(ILuaConverter<int> intConverter, LuaValue source) =>
        source.Type is LuaValueType.Nil ? ResetEvent.None : (ResetEvent) intConverter.ConvertToEngine(source);
}

/// <summary>
/// The <c>RegisterFlag</c> function of the Card, Character and Game tables. Each table says which kind of handler its first argument is
/// (<see cref="ReadHandler"/>), so <c>card:RegisterFlag(...)</c> rejects a character, and <c>Game.RegisterFlag(...)</c> takes a player number.
/// The arguments are read by hand, because the reset is optional and <c>LuaFuncArgumentsReader</c> needs every argument to be present.
/// </summary>
internal abstract class RegisterFlagFunctionBase : ILuaFunction<RegisterFlagRequest>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly IAbilityService abilityService;

    protected RegisterFlagFunctionBase(ILuaConverter<int> intConverter, IAbilityService abilityService)
    {
        this.intConverter = intConverter;
        this.abilityService = abilityService;
    }

    protected abstract AbilityHandler ReadHandler(LuaValue source);

    public RegisterFlagRequest Decode(LuaFuncArguments args) => new(
        ReadHandler(LuaFlags.Arg(args, 0)),
        LuaFlags.ReadGroup(intConverter, LuaFlags.Arg(args, 1)),
        LuaFlags.ReadReset(intConverter, LuaFlags.Arg(args, 2)));

    public LuaValue Handle(RegisterFlagRequest request)
    {
        abilityService.RegisterFlag(request.Handler, request.Group, request.Reset);
        return LuaValue.Nil;
    }
}

/// <summary>The <c>GetFlag</c> function of the Card, Character and Game tables. See <see cref="RegisterFlagFunctionBase"/>.</summary>
internal abstract class GetFlagFunctionBase : ILuaFunction<GetFlagRequest>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly IAbilityService abilityService;

    protected GetFlagFunctionBase(ILuaConverter<int> intConverter, IAbilityService abilityService)
    {
        this.intConverter = intConverter;
        this.abilityService = abilityService;
    }

    protected abstract AbilityHandler ReadHandler(LuaValue source);

    public GetFlagRequest Decode(LuaFuncArguments args) => new(
        ReadHandler(LuaFlags.Arg(args, 0)),
        LuaFlags.ReadGroup(intConverter, LuaFlags.Arg(args, 1)));

    public LuaValue Handle(GetFlagRequest request) =>
        intConverter.ConvertToScript(abilityService.GetFlag(request.Handler, request.Group));
}
