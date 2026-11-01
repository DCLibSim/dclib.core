namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using LuaUserData;
using NuLua;

/// <summary>Attaches the ID-kind method table to userdata produced by an ID converter.</summary>
internal sealed class LuaIdConverterDecorator<TEngine>(
    ILuaConverter<TEngine> inner,
    LuaIdKind kind,
    LuaIdFactory idFactory) : ILuaConverter<TEngine>
{
    public TEngine ConvertToEngine(LuaValue source) => inner.ConvertToEngine(source);

    public LuaValue ConvertToScript(TEngine target) =>
        idFactory.Attach(kind, inner.ConvertToScript(target));
}
