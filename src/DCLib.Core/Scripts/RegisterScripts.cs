namespace DCLib.Core.Scripts;

using DCLib.Core.Game;
using NLua;

/// <summary>
/// A set of extension methods for registering DCLib functions to a Lua instance.
/// </summary>
public static class RegisterScripts
{
    /// <summary>
    /// Registers all DCLib functions to the provided Lua instance.
    /// </summary>
    /// <param name="lua">The lua instance to register to.</param>
    /// <returns>The lua instance it was registered to.</returns>
    public static Lua RegisterDcLibFunctions(this Lua lua)
    {
        Game.RegisterFunctions(lua);
        Ability.RegisterFunctions(lua);
        GameCard.RegisterFunctions(lua);

        return lua;
    }
}
