namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Exceptions;
using NuLua;

internal sealed class LuaULongConverter : ILuaConverter<ulong>
{
    public ulong ConvertToEngine(LuaValue source) => Read(source);

    public LuaValue ConvertToScript(ulong target) => target;

    private ulong Read(LuaValue value) =>
        value.Type is LuaValueType.Number
            ? ulong.Parse(value.ToString())
            : throw new InvalidLuaDataTypeException<ulong>(value);
}