namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Exceptions;
using NuLua;

internal sealed class LuaULongConverter : ILuaConverter<ulong>
{
    public ulong ConvertToEngine(LuaValue source) => Read(source);

    public LuaValue ConvertToScript(ulong target) => target;

    private ulong Read(LuaValue value)
    {
        if (value.Type is not LuaValueType.Number)
        {
            throw new InvalidLuaDataTypeException<ulong>(value);
        }

        if (!value.TryRead<long>(out var result))
        {
            throw new InvalidLuaDataTypeException<ulong>(value);
        }

        // As the NuLua interpreter stores it as a double, and signed 64-bit integer. We just have to convert that back into
        // an unsigned 64-bit integer.
        return (ulong) result;
    }
}