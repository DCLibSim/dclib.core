namespace DCLib.Effects.LuaHost.Exceptions;

public class MissingLuaFieldException(string fieldName) : Exception($"Missing required field '{fieldName}' in Lua table.");