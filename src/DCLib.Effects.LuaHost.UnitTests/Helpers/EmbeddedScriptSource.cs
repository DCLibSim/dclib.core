namespace DCLib.Effects.LuaHost.UnitTests.Helpers;

/// <summary>
/// The tests' <see cref="ILuaScriptSource"/>: reads the .lua files embedded in this assembly (TestScripts\**\*.lua), which stand in for
/// the folder that holds Initialise.lua. <see cref="LuaPuzzleMockCreator"/> registers it, so a test never defines its own source.
/// A name is the path under TestScripts with forward slashes, for example <c>Digivolve.lua</c> or <c>LoadScript/First.lua</c>.
/// </summary>
internal sealed class EmbeddedScriptSource : ILuaScriptSource
{
    private readonly List<string> reads = [];

    /// <summary>The names that were asked for, in order, whether or not a script was found.</summary>
    public IReadOnlyList<string> Reads => reads;

    public async Task<string?> ReadAsync(string name, CancellationToken cancellationToken = default)
    {
        reads.Add(name);

        // A real host reads from a disk, a bundle or the network, so this never completes synchronously either.
        await Task.Yield();

        var assembly = typeof(EmbeddedScriptSource).Assembly;
        var suffix = ".TestScripts." + name.Replace('/', '.');
        var resourceName = assembly.GetManifestResourceNames()
            .SingleOrDefault(resource => resource.EndsWith(suffix, StringComparison.Ordinal));
        if (resourceName is null)
        {
            return null;
        }

        await using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
