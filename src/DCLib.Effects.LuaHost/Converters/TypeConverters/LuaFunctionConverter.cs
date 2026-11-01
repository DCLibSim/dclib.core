namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaFunctionConverter : ILuaConverter<LuaFunction>
{
    public LuaFunction ConvertToEngine(LuaValue source) =>
        source.Type is LuaValueType.Function
            ? source.Read<LuaFunction>()
            : throw new InvalidLuaDataTypeException<LuaFunction>(source);

    public LuaValue ConvertToScript(LuaFunction target) =>
        throw new NotSupportedException("Converting engine Lua functions back to Lua values is not supported.");
}
