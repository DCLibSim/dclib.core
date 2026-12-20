namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Builder;
using Core.Rules.Abstractions.Types;
using Exceptions;
using NuLua;

/// <summary>
/// Reads and writes an ability's activation count limit, <c>{ count = 1, group = 0, reset = COUNT_RESET_TURN, set_id = "BT1-001" }</c>.
/// Only <c>count</c> is required: <c>count_limit = { count = 1 }</c> is "once per turn". <c>group</c> is 0 by default (abilities of one handler
/// with the same group share their count), <c>reset</c> is the turn by default, and a <c>set_id</c> makes the count shared across the game.
/// </summary>
internal sealed class LuaActivationCountLimitConverter(
    LuaStateAccessor stateAccessor,
    ILuaConverter<string> stringLuaConverter,
    ILuaConverter<int> intLuaConverter) : ILuaConverter<ActivationCountLimit>
{
    private const string CountField = "count";
    private const string GroupField = "group";
    private const string ResetField = "reset";
    private const string SetIdField = "set_id";

    public ActivationCountLimit ConvertToEngine(LuaValue source)
    {
        if (!source.TryRead<LuaTable>(out var table))
        {
            throw new InvalidLuaDataTypeException<ActivationCountLimit>(source);
        }

        var count = table[CountField];
        if (count.Type is LuaValueType.Nil)
        {
            throw new MissingLuaFieldException(CountField);
        }

        var group = table[GroupField];
        var reset = table[ResetField];
        var setId = table[SetIdField];
        return new ActivationCountLimit(
            (uint) intLuaConverter.ConvertToEngine(count),
            group.Type is LuaValueType.Nil ? 0u : (uint) intLuaConverter.ConvertToEngine(group),
            reset.Type is LuaValueType.Nil ? AbilityCountResetType.Turn : (AbilityCountResetType) intLuaConverter.ConvertToEngine(reset),
            setId.Type is LuaValueType.Nil ? null : stringLuaConverter.ConvertToEngine(setId));
    }

    public LuaValue ConvertToScript(ActivationCountLimit target)
    {
        var state = stateAccessor.State
            ?? throw new InvalidOperationException("The Lua state is not initialized.");
        var table = state.CreateTable();
        table[CountField] = intLuaConverter.ConvertToScript((int) target.Count);
        table[GroupField] = intLuaConverter.ConvertToScript((int) target.Group);
        table[ResetField] = intLuaConverter.ConvertToScript((int) target.ResetType);
        if (target.SetId is { } setId)
        {
            table[SetIdField] = stringLuaConverter.ConvertToScript(setId);
        }

        return table;
    }
}
