namespace DCLib.Effects.LuaHost.Exceptions;

using NuLua;

public class InvalidLuaDataTypeException<TValue> : Exception
{
    public InvalidLuaDataTypeException(LuaValue value) : base($"DCLib Type {typeof(TValue)} could not be converted from Lua {value.Type}.")
    {
    }

    public InvalidLuaDataTypeException(string message) : base(message)
    {
        
    }
}