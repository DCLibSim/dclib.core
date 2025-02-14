namespace DCLib.Core.Extensions;

using NLua;

internal static class LuaExtensions
{
    public static LuaFunction RegisterFunction<TEntity>(this Lua lua, string methodName) where TEntity : class
    {
        return lua.RegisterFunction(methodName, typeof(TEntity).GetMethod(methodName));
    }
}
