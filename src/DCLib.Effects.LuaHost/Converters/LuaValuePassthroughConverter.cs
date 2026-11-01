namespace DCLib.Effects.LuaHost.Converters;

using NuLua;

internal sealed class LuaValuePassthroughConverter : IConverter<LuaValue, LuaValue>
{
    public LuaValue ConvertToTarget(LuaValue value, LuaConversionContext context) => value;

    public LuaValue ConvertToSource(LuaValue value, LuaConversionContext context) => value;
}
