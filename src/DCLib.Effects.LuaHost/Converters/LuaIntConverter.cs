namespace DCLib.Effects.LuaHost.Converters;

using NuLua;

internal sealed class LuaIntConverter : IConverter<LuaValue, int?>
{
    public int? ConvertToTarget(LuaValue value, LuaConversionContext context) =>
        Read(value);

    public LuaValue ConvertToSource(int? value, LuaConversionContext context) =>
        value is { } number ? number : LuaValue.Nil;

    public int? Read(LuaValue value) =>
        value.Type == LuaValueType.Number ? (int)value.Read<double>() : null;
}
