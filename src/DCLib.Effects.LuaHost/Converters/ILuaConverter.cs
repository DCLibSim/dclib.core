namespace DCLib.Effects.LuaHost.Converters;

using NuLua;

internal interface ILuaConverter<TEngine>
{
    public TEngine ConvertToEngine(LuaValue source);

    public LuaValue ConvertToScript(TEngine target);
}