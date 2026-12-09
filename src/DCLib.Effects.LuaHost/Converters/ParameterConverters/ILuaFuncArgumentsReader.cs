namespace DCLib.Effects.LuaHost.Converters.ParameterConverters;

using NuLua;

internal interface ILuaFuncArgumentsReader
{
    /// <summary>Decodes a request record using <see cref="LuaFuncArgumentAttribute"/> metadata.</summary>
    /// <typeparam name="TRequest">The request record type.</typeparam>
    /// <param name="arguments">The Lua function arguments.</param>
    /// <returns>The decoded request.</returns>
    public TRequest Read<TRequest>(LuaFuncArguments arguments);

    /// <summary>Decodes a request record from a Lua table using <see cref="LuaTableFieldAttribute"/> metadata.</summary>
    /// <typeparam name="TRequest">The request record type.</typeparam>
    /// <param name="table">The Lua table containing the request fields.</param>
    /// <returns>The decoded request.</returns>
    public TRequest ReadTable<TRequest>(LuaTable table) where TRequest : new();
}
