namespace DCLib.Effects.LuaHost.Builder;

using NuLua;

/// <summary>
/// Runs Lua source through NuLua's async API, so the script can call async functions such as <c>Game.LoadScript</c>.
/// </summary>
internal static class LuaScriptRunner
{
    /// <summary>
    /// Runs a script to completion.
    /// </summary>
    /// <remarks>
    /// The script is wrapped in a function and started with <c>InvokeAsync</c>, because only a function started that way can be
    /// suspended by an async function. The wrapper opens on the script's first line, so error line numbers still match the file,
    /// and the newline before <c>end</c> keeps a script that finishes on a <c>--</c> comment valid.
    /// </remarks>
    public static async ValueTask RunAsync(ILuaState state, string script, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(script);
        var chunk = state.DoString($"return function(...) {script}\nend")[0].Read<LuaFunction>();
        await chunk.InvokeAsync(Array.Empty<LuaValue>(), cancellationToken);
    }
}
