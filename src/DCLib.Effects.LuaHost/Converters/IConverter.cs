namespace DCLib.Effects.LuaHost.Converters;

using NuLua;

internal interface IConverter<TEngine>
{
    public TEngine ConvertToTarget(LuaValue source);

    public LuaValue ConvertToSource(TEngine target);
}