namespace DCLib.Effects.LuaHost;

/// <summary>
/// Where Lua scripts are read from. The client or server implements it and registers it next to <c>AddDcLibLuaHost</c>,
/// so the Lua host itself never touches the file system, and a script asks for another script by name only.
/// </summary>
/// <remarks>
/// <c>Game.LoadScript("name.lua")</c> reads through this interface. By convention the names resolve against the same
/// location as <c>Initialise.lua</c>, but that is for the implementation to decide: the host only ever passes a relative,
/// forward-slash name (never a rooted path, and never one that contains <c>..</c>). The method is asynchronous because the host
/// may read from a disk, a bundle or the network.
/// </remarks>
public interface ILuaScriptSource
{
    /// <summary>
    /// Reads the source of a script.
    /// </summary>
    /// <param name="name">The relative script name, for example <c>"Utility.lua"</c> or <c>"procedures/Digivolve.lua"</c>.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The Lua source, or <see langword="null"/> if there is no script with that name.</returns>
    public ValueTask<string?> ReadAsync(string name, CancellationToken cancellationToken = default);
}
