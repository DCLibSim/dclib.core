namespace DCLib.Effects.LuaHost.Exceptions;

/// <summary>
/// A script asked for another script by name and the <see cref="ILuaScriptSource"/> has none with that name.
/// </summary>
public class LuaScriptNotFoundException(string scriptName)
    : Exception($"Lua script '{scriptName}' was not found by the script source.")
{
    /// <summary>
    /// The name of the script that was not found.
    /// </summary>
    public string ScriptName { get; } = scriptName;
}
