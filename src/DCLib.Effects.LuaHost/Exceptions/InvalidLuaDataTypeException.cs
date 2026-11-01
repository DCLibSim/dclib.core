namespace DCLib.Effects.LuaHost.Exceptions;

using NuLua;

public class InvalidLuaDataTypeException<TValue>(LuaValue value) : Exception($"DCLib Type {typeof(TValue)} could not be converted from Lua {value.Type}.");