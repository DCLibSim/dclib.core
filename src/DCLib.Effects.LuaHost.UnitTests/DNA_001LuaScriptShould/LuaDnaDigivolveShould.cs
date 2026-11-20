namespace DCLib.Effects.LuaHost.UnitTests.DNA_001LuaScriptShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

/// <summary>
/// DNA Digivolution (DNA-001.lua) registers a Procedure from the hand through <c>DnaDigivolve.Register</c> in DnaDigivolve.lua.
/// The card needs a Red Level 3 character first and a Blue Level 3 character second, in the order the colours are printed on it.
/// Not compiled or run when written. The draw and the Unsuspended state have no public query, so they are not asserted here.
/// </summary>
public class LuaDnaDigivolveShould
{
    private const string DnaNumber = "DNA-001";
    private const int RedCardName = 1;
    private const int BlueCardName = 2;
    private const int DnaCardName = 3;

    /// <summary>
    /// Scenario: a Red Level 3 and a Blue Level 3 character are in the Battle Area, and the DNA card is in hand. The player chooses the Procedure.
    /// Expected: the DNA card is the top card of the Red character, under it are the Red character's old top card and then the Blue
    /// character's top card, and the Blue character no longer exists.
    /// </summary>
    [Fact]
    public async Task MergeBothCharactersUnderTheDnaCardInColourOrder()
    {
        var (setup, firstId, secondId) = await ArrangeAsync(firstColour: Colour.Red, secondColour: Colour.Blue);
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();
        var firstTop = characterService.GetTopCard(firstId);
        var secondTop = characterService.GetTopCard(secondId);

        await ChooseProcedure(setup);

        Assert.Equal(DnaCardName, characterService.GetNames(firstId).Single());
        Assert.Equal([firstTop, secondTop], characterService.GetDigivolutionCards(firstId));
        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();
        Assert.Equal([firstId], gameStateService.GetMatchingCharacters(new Player(0), _ => true, Location.BattleArea, 0, []));
    }

    /// <summary>
    /// Scenario: the character that would go second does not match (both are Red). Expected: the Procedure is not offered and nothing merges.
    /// </summary>
    [Fact]
    public async Task NotOfferProcedureWithoutASecondMatchingCharacter()
    {
        var (setup, _, _) = await ArrangeAsync(firstColour: Colour.Red, secondColour: Colour.Red);
        IEnumerable<IGameStateAction>? offered = null;
        CaptureOfferedActions(setup, actions => offered = actions);

        await ProceedToMainPhase(setup);
        await setup.PuzzleHandler.HandleAsync();

        Assert.NotNull(offered);
        Assert.DoesNotContain(offered, action => action is ProcedureCardAction);
        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();
        Assert.Equal(2, gameStateService.GetMatchingCharacters(new Player(0), _ => true, Location.BattleArea, 0, []).Count);
    }

    private static void CaptureOfferedActions(LuaPuzzleMockCreator setup, Action<IEnumerable<IGameStateAction>> capture)
    {
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns<IGameStateAction>(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                capture(actions);
                return actions.OfType<ProcedureCardAction>().FirstOrDefault() as IGameStateAction
                    ?? actions.OfType<PassTurnAction>().First();
            });
    }

    private static async Task ChooseProcedure(LuaPuzzleMockCreator setup)
    {
        CaptureOfferedActions(setup, _ => { });
        await ProceedToMainPhase(setup);
        await setup.PuzzleHandler.HandleAsync();
    }

    private static async Task<(LuaPuzzleMockCreator Setup, GameCharacterId FirstId, GameCharacterId SecondId)> ArrangeAsync(
        Colour firstColour,
        Colour secondColour)
    {
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var dnaScript = await EmbeddedScripts.ReadAsync("DNA-001.lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        puzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);

        GameCharacterId CreateCharacter(Colour colour, int name)
        {
            var card = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = colour, Level = 3, CardName = name, PlayCost = 3, DP = 3000 };
            var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
            return puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
        }

        var firstId = CreateCharacter(firstColour, RedCardName);
        var secondId = CreateCharacter(secondColour, BlueCardName);

        var dna = new Card { SetId = DnaNumber, CardType = CardTypes.Digimon, Colour = Colour.Red, Level = 4, CardName = DnaCardName, PlayCost = 6, DP = 6000 };
        var dnaCardId = puzzleHandler.AddCardToLocation(player, dna, Location.Hand);

        await setup.LuaScriptRuntime.InitialiseAsync(initialiseScript, new Dictionary<string, string> { { DnaNumber, dnaScript } });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(dnaCardId, DnaNumber);
        return (setup, firstId, secondId);
    }

    private static async Task ProceedToMainPhase(LuaPuzzleMockCreator setup)
    {
        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();
        while (gameStateService.GetTurnPhase() != TurnPhase.Main)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        await setup.PuzzleHandler.HandleAsync();
    }
}
