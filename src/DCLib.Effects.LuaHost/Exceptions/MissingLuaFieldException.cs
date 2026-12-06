namespace DCLib.Effects.LuaHost.Exceptions;

/// <summary>
/// A Lua table that was decoded into a request is missing a required field.
/// </summary>
/// <param name="fieldName">The name of the missing field.</param>
public class MissingLuaFieldException(string fieldName) : Exception($"Missing required field '{fieldName}' in Lua table.");