namespace DCLib.Core.Scripts;

using DCLib.Core.Game;
using NLua;

public static class RegisterScripts
{
    public static Lua RegisterDCLibFunctions(this Lua lua)
    {
        Ability.RegisterFunctions(lua);
        GameCard.RegisterFunctions(lua);

        return lua;
    }
}
