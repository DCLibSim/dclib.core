namespace DCLib.Effects.Lua.UnitTests.ST1_03LuaScriptShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// TDD: written against the desired runtime contract, not against what DCLibScriptRuntime does today.
/// Smoke tests of the Lua interpreter path, not of the rules engine.
/// Agumon (ST1-03.lua) registers a Digivolve Procedure from the hand through the shared
/// <c>Digivolve.Register({ colour = RED, level = 2, cost = 0 })</c> utility in Initialise.lua.
/// The scripts are used exactly as written. The runtime must therefore provide what they rely on:
/// <c>GetId()</c>, and the target queries <c>target:IsColour(...)</c> and <c>target:IsLevel(...)</c>.
/// </summary>
public class LuaAgumonDigivolveShould
{
    private const string AgumonNumber = "ST1-03";

    [Fact]
    public async Task OfferProcedureForRedLevel2Character()
    {
        var (procedureService, player, baseCharacterId) = await ArrangeAsync(baseColour: Colour.Red);

        var procedures = procedureService.GetAvailableProcedures(player);

        Assert.Contains(procedures, procedure => procedure.GameCharacterId == baseCharacterId);
    }

    [Fact]
    public async Task NotOfferProcedureForCharacterOfAnotherColour()
    {
        var (procedureService, player, baseCharacterId) = await ArrangeAsync(baseColour: Colour.Blue);

        var procedures = procedureService.GetAvailableProcedures(player);

        Assert.DoesNotContain(procedures, procedure => procedure.GameCharacterId == baseCharacterId);
    }

    /// <summary>
    /// A Digimon with the given colour (Level 2) on the field, and the scripted Agumon in hand,
    /// with Agumon's abilities registered from its Lua script.
    /// </summary>
    private static async Task<(IProcedureService ProcedureService, Player Player, GameCharacterId BaseCharacterId)>
        ArrangeAsync(Colour baseColour)
    {
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var agumonScript = await EmbeddedScripts.ReadAsync("ST1-03.lua");

        var setup = LuaPuzzleMockCreator.Create();
        var runtime = setup.LuaScriptRuntime;
        var puzzleHandler = setup.PuzzleHandler;

        puzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // ASSUMED: Card has a Level property. Adjust if it is named differently.
        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            Colour = baseColour,
            Level = 2,
            CardName = 1,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        var agumon = new Card
        {
            SetId = AgumonNumber,
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            Level = 3,
            CardName = 2,
            PlayCost = 1,
            DP = 1000,
        };
        var agumonCardId = puzzleHandler.AddCardToLocation(player, agumon, Location.Hand);

        await runtime.InitialiseAsync(setup.ServiceProvider);
        await runtime.LoadScriptsAsync(initialiseScript, [agumonScript]);
        var registered = await runtime.RegisterCardAbilitiesAsync(agumonCardId, AgumonNumber);
        Assert.True(registered, "ST1-03.lua should have defined a card for ST1-03.");

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        return (procedureService, player, baseCharacterId);
    }
}