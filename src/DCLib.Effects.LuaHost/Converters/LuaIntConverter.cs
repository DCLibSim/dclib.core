namespace DCLib.Effects.LuaHost.Converters;

using Exceptions;
using NuLua;

internal sealed class LuaIntConverter : IConverter<int>
{
    public int ConvertToTarget(LuaValue value) => Read(value);

    public LuaValue ConvertToSource(int value) => value;

    private int Read(LuaValue value) =>
        value.Type is LuaValueType.Number
            ? value.Read<int>()
            : throw new InvalidLuaDataTypeException<int>(value);
}
