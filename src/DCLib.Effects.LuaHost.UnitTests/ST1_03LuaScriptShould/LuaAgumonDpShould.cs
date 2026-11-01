namespace DCLib.Effects.LuaHost.UnitTests.ST1_03LuaScriptShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>
/// Scenario (per developer): this is a smoke test of the Lua interpreter path, not of the rules engine.
/// Agumon (ST1-03) is read from its .lua file, embedded in this test assembly (TestScripts\*.lua);
/// each physical copy's printed [Continuous] "+1000 DP" ability must raise its character's DP from 1000 to 2000.
/// </summary>
public class LuaAgumonDpShould
{
    private const string AgumonNumber = "ST1-03";
    private const int BaseDp = 1000;

    [Fact]
    public async Task GiveEachAgumonPlus1000DpFromItsLuaScript()
    {
        var cancellationToken = CancellationToken.None;
        
        // Arrange: scripts are read from the assembly's embedded resources, exactly as written in TestScripts\.
        var initialiseScript = await ReadEmbeddedScriptAsync("Initialise.lua");
        var agumonScript = await ReadEmbeddedScriptAsync("ST1-03.lua");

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
        puzzleHandler.AddCardToCharacter(agumon, characterId, Location.TopCard);
        var secondCardId = puzzleHandler.AddCardToLocation(player, agumon, Location.BattleArea | Location.TopCard);
        var secondCharacterId = puzzleHandler.CreateCharacterOnField(player, secondCardId, Location.BattleArea);
        puzzleHandler.AddCardToCharacter(agumon, secondCharacterId, Location.TopCard);

        // Act: run the Lua scripts, then register Agumon's abilities for this card instance.
        await runtime.InitialiseAsync(setup.ServiceProvider, cancellationToken);
        var scriptDictionary = new Dictionary<string, string>
        {
            {AgumonNumber, agumonScript}
        };
        await runtime.LoadScriptsAsync(initialiseScript, scriptDictionary, cancellationToken);
        await runtime.RegisterCardAbilitiesAsync(cardId, AgumonNumber, cancellationToken);
        await runtime.RegisterCardAbilitiesAsync(secondCardId, AgumonNumber, cancellationToken);

        // Applied effects are recalculated when the tracked game state changes.
        await puzzleHandler.HandleAsync(cancellationToken);

        // Assert
        Assert.Equal(BaseDp + 1000, characterService.GetDp(characterId));
        Assert.Equal(BaseDp + 1000, characterService.GetDp(secondCharacterId));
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