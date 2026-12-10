namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Builder;
using Core.Rules.Abstractions.Types;
using Exceptions;
using NuLua;

/// <summary>
/// Reads and writes an ability description, <c>{ set_id = "BT1-001", value = 1 }</c>: the set id of the string table to look in,
/// and the string's index within it.
/// </summary>
internal sealed class LuaStringIdentifierConverter(
    LuaStateAccessor stateAccessor,
    ILuaConverter<string> stringLuaConverter,
    ILuaConverter<int> intLuaConverter) : ILuaConverter<StringIdentifier>
{
    private const string SetIdField = "set_id";
    private const string ValueField = "value";

    public StringIdentifier ConvertToEngine(LuaValue source)
    {
        if (!source.TryRead<LuaTable>(out var table))
        {
            throw new InvalidLuaDataTypeException<StringIdentifier>(source);
        }

        var setId = table[SetIdField];
        if (setId.Type is LuaValueType.Nil)
        {
            throw new MissingLuaFieldException(SetIdField);
        }

        var value = table[ValueField];
        if (value.Type is LuaValueType.Nil)
        {
            throw new MissingLuaFieldException(ValueField);
        }

        return new StringIdentifier(stringLuaConverter.ConvertToEngine(setId), intLuaConverter.ConvertToEngine(value));
    }

    public LuaValue ConvertToScript(StringIdentifier target)
    {
        var state = stateAccessor.State
            ?? throw new InvalidOperationException("The Lua state is not initialized.");
        var table = state.CreateTable();
        table[SetIdField] = stringLuaConverter.ConvertToScript(target.SetId);
        table[ValueField] = intLuaConverter.ConvertToScript(target.Value);
        return table;
    }
}
