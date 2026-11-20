namespace DCLib.Effects.LuaHost.UnitTests.Helpers;

/// <summary>
/// Reads the .lua files embedded in this test assembly (TestScripts\*.lua).
/// Matches by file name suffix so tests do not depend on the project's root namespace or on how the
/// folder name appears in the generated resource name. File names must therefore be unique.
/// </summary>
internal static class EmbeddedScripts
{
    public static async Task<string> ReadAsync(string fileName, CancellationToken cancellationToken = default)
    {
        var assembly = typeof(EmbeddedScripts).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith("." + fileName, StringComparison.Ordinal));

        await using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}