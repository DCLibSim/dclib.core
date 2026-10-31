namespace DCLib.Effects.Lua.UnitTests;

using DCLib.Effects.Lua.UnitTests.Mock;

/// <summary>
/// The two shipped scripts, loaded exactly as the runtime would load them:
/// Scripts/initialise.lua (shared) and Scripts/example-dp-buff.lua (card EX1-001).
/// Scenario: EX1-001 reads "[Continuous] This Digimon gets +1000 DP."
/// </summary>
public sealed class DpBuffScriptTests
{
    private readonly LuaPuzzleMockCreator mock = LuaPuzzleMockCreator.Create();

    [Fact]
    public async Task RegisterDpBuffScript()
    {
        
    }
}