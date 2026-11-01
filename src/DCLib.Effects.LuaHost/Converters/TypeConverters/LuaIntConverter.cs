namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaIntConverter : ILuaConverter<int>
{
    public int ConvertToEngine(LuaValue value) => Read(value);

    public LuaValue ConvertToScript(int value) => value;

    private int Read(LuaValue value) =>
        value.Type is LuaValueType.Number
            ? value.Read<int>()
            : throw new InvalidLuaDataTypeException<int>(value);
}
