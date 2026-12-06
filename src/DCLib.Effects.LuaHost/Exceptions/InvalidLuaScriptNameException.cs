namespace DCLib.Effects.LuaHost.Exceptions;

/// <summary>
/// A script asked for another script with a name that is not a plain relative name (empty, rooted, using a backslash, or containing "." or ".." segments).
/// </summary>
public class InvalidLuaScriptNameException(string scriptName)
    : Exception($"'{scriptName}' is not a valid Lua script name. Use a relative name with forward slashes, such as 'Utility.lua'.")
{
    /// <summary>
    /// The script name that was rejected.
    /// </summary>
    public string ScriptName { get; } = scriptName;
}
