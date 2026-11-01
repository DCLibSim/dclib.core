namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaStringConverter : ILuaConverter<string>
{
    public string ConvertToEngine(LuaValue source) =>
        source.Type is LuaValueType.String
            ? source.Read<string>()
            : throw new InvalidLuaDataTypeException<string>(source);

    public LuaValue ConvertToScript(string target) => target;
}
