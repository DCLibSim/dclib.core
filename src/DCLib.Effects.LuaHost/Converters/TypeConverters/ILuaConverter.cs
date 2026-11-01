namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using NuLua;

internal interface ILuaConverter<TEngine>
{
    public TEngine ConvertToEngine(LuaValue source);

    public LuaValue ConvertToScript(TEngine target);
}