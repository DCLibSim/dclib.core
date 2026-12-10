namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaLongConverter : ILuaConverter<long>
{
    public long ConvertToEngine(LuaValue value) => Read(value);

    public LuaValue ConvertToScript(long value) => value;

    private long Read(LuaValue value) =>
        value.Type is LuaValueType.Number
            ? value.Read<long>()
            : throw new InvalidLuaDataTypeException<long>(value);
}