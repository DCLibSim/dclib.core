namespace DCLib.Effects.LuaHost.Builder;

using NuLua;

/// <summary>
/// A Lua function that decodes its arguments and returns a Lua value.
/// </summary>
internal interface ILuaTupleFunction<TRequest>
{
    /// <summary>
    /// Decodes the lua function arguments into a strongly-typed request object.
    /// </summary>
    /// <param name="args">The Lua function arguments.</param>
    /// <returns>The decoded request object.</returns>
    public TRequest Decode(LuaFuncArguments args);

    /// <summary>
    /// Handles the decoded request and returns a Lua value.
    /// </summary>
    /// <param name="request">The decoded request object.</param>
    /// <returns>The Lua value result.</returns>
    public LuaValue[] Handle(TRequest request);
}
