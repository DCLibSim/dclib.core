namespace DCLib.Effects.Lua.UnitTests.ST1_03LuaScriptShould;

using Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>
/// Scenario (per developer): this is a smoke test of the Lua interpreter path, not of the rules engine.
/// Agumon (ST1-03) is read from its .lua file, embedded in this test assembly (TestScripts\*.lua);
/// its printed [Continuous] "+1000 DP" ability
/// must end up as an applied effect that raises the character's DP from 1000 to 2000.
/// </summary>
public class LuaAgumonDpShould
{
    private const string AgumonNumber = "ST1-03";
    private const int BaseDp = 1000;

    [Fact]
    public async Task GiveAgumonPlus1000DpFromItsLuaScript()
    {
        var cancellationToken = CancellationToken.None;
        
        // Arrange: scripts are read from the assembly's embedded resources, exactly as written in TestScripts\.
        var initialiseScript = await ReadEmbeddedScriptAsync("Initialise.lua");
        var agumonScript = await ReadEmbeddedScriptAsync("ST1-03.lua");

        // ST1-03.lua starts with `local setId, id = GetId()`, but DCLibScriptRuntime does not define GetId yet.
        // Until the contract provides it, the test supplies it, bound to the card number under test.
        // Remove this line once the runtime exposes GetId.
        initialiseScript += $"\nfunction GetId() return \"{AgumonNumber}\", 0 end\n";

        var setup = LuaPuzzleMockCreator.Create();
        var runtime = setup.LuaScriptRuntime;
        var puzzleHandler = setup.PuzzleHandler;
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        puzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);

        var agumon = new Card
        {
            SetId = AgumonNumber,
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 3,
            PlayCost = 3,
            DP = BaseDp,
        };
        var cardId = puzzleHandler.AddCardToLocation(player, agumon, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);

        // Act: run the Lua scripts, then register Agumon's abilities for this card instance.
        await runtime.InitialiseAsync(setup.ServiceProvider, cancellationToken);
        await runtime.LoadScriptsAsync(initialiseScript, [agumonScript], cancellationToken);
        var registered = await runtime.RegisterCardAbilitiesAsync(cardId, AgumonNumber, cancellationToken);

        // Applied effects are recalculated when the tracked game state changes.
        await puzzleHandler.HandleAsync(cancellationToken);

        // Assert
        Assert.True(registered, "ST1-03.lua should have defined a card for ST1-03.");
        Assert.Equal(BaseDp + 1000, characterService.GetDp(characterId));
    }

    /// <summary>
    /// Reads a script embedded in this test assembly. Matches by file name suffix so the test does not
    /// depend on the project's root namespace or folder name in the generated resource name.
    /// </summary>
    private static async Task<string> ReadEmbeddedScriptAsync(string fileName)
    {
        var assembly = typeof(LuaAgumonDpShould).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith("." + fileName, StringComparison.Ordinal));

        await using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
}