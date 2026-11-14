namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Exceptions;
using NuLua;

internal sealed class LuaULongConverter : ILuaConverter<ulong>
{
    public ulong ConvertToEngine(LuaValue source) => Read(source);

    public LuaValue ConvertToScript(ulong target) => target;

    private ulong Read(LuaValue value) =>
        value.Type is LuaValueType.Number
            ? ulong.Parse(value.ToString()) // NuLua converts numbers into a double or float first, making us lose precision on conversion to longs.
            : throw new InvalidLuaDataTypeException<ulong>(value);
}