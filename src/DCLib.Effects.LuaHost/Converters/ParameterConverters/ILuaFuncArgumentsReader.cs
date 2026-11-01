namespace DCLib.Effects.LuaHost.Converters.ParameterConverters;

using NuLua;

internal interface ILuaFuncArgumentsReader
{
    /// <summary>Decodes a request record using <see cref="LuaFuncArgumentAttribute"/> metadata.</summary>
    /// <typeparam name="TRequest">The request record type.</typeparam>
    /// <param name="arguments">The Lua function arguments.</param>
    /// <returns>The decoded request.</returns>
    public TRequest Read<TRequest>(LuaFuncArguments arguments);
}
