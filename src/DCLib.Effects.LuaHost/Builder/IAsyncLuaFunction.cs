namespace DCLib.Effects.LuaHost.Builder;

using NuLua;

/// <summary>
/// A Lua function whose work is asynchronous, for example an engine action that may open an interrupt window.
/// The Lua script calls it like any other function and is suspended until it completes.
/// It can only be called from a Lua function that was started with NuLua's async API (<c>InvokeAsync</c>).
/// </summary>
internal interface IAsyncLuaFunction<TRequest>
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
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The Lua value result.</returns>
    public ValueTask<LuaValue> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
