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
///
/// Written against the intended design, not the current code: the Procedure creates a NEW character from the DNA card
/// (<c>Game.CreateCharacter</c>, which skips the play trigger) and then merges the first and the second character into it
/// (<c>character:Merge</c>, once each). Both old characters therefore leave the field, and the new character is Unsuspended.
/// Not compiled or run when written. The draw and the Unsuspended state have no public query, so they are not asserted here.
/// </summary>
public class LuaDnaDigivolveShould
{
    private const string DnaNumber = "DNA-001";
    private const int FirstBaseName = 1;
    private const int FirstTopName = 2;
    private const int SecondBaseName = 3;
    private const int SecondTopName = 4;
    private const int DnaCardName = 5;

    /// <summary>
    /// Scenario: a Red Level 3 character (a Level 2 card under a Level 3 card) and a Blue Level 3 character (the same shape) are in the Battle Area,
    /// and the DNA card is in hand. The player chooses the Procedure.
    /// Expected: one character is left in the Battle Area and it is a new one. The DNA card is its top card, and under it are, in order, the first
    /// character's old top card and its base card, then the second character's old top card and its base card.
    /// </summary>
    [Fact]
    public async Task CreateOneNewCharacterWithTheFirstCharactersCardsThenTheSecondsUnderTheDnaCard()
    {
        var arranged = await ArrangeAsync(firstColour: Colour.Red, secondColour: Colour.Blue);
        var characterService = arranged.Setup.ServiceProvider.GetRequiredService<ICharacterService>();
        var firstCards = Stack(characterService, arranged.FirstId);
        var secondCards = Stack(characterService, arranged.SecondId);

        await ChooseProcedure(arranged.Setup);

        var remaining = BattleAreaCharacters(arranged.Setup);
        var merged = Assert.Single(remaining);
        Assert.NotEqual(arranged.FirstId, merged);
        Assert.NotEqual(arranged.SecondId, merged);
        Assert.Equal(arranged.DnaCardId, characterService.GetTopCard(merged));
        Assert.Equal(DnaCardName, characterService.GetNames(merged).Single());
        Assert.Equal([..firstCards, ..secondCards], characterService.GetDigivolutionCards(merged));
    }

    /// <summary>
    /// Scenario: no other character matches the second requirement (both characters are Red).
    /// Expected: the Procedure is not offered, and both characters are untouched.
    /// </summary>
    [Fact]
    public async Task NotOfferProcedureWithoutASecondMatchingCharacter()
    {
        var arranged = await ArrangeAsync(firstColour: Colour.Red, secondColour: Colour.Red);
        IEnumerable<IGameStateAction>? offered = null;
        CaptureOfferedActions(arranged.Setup, actions => offered = actions);

        await ProceedToMainPhase(arranged.Setup);
        await arranged.Setup.PuzzleHandler.HandleAsync();

        Assert.NotNull(offered);
        Assert.DoesNotContain(offered, action => action is ProcedureCardAction);
        Assert.Equal([arranged.FirstId, arranged.SecondId], BattleAreaCharacters(arranged.Setup).OrderBy(c => c.Equals(arranged.FirstId) ? 0 : 1));
    }

    // The character's cards, top card first, then its digivolution cards.
    private static List<GameCardId> Stack(ICharacterService characterService, GameCharacterId characterId) =>
        [characterService.GetTopCard(characterId), ..characterService.GetDigivolutionCards(characterId)];

    private static IReadOnlyList<GameCharacterId> BattleAreaCharacters(LuaPuzzleMockCreator setup) =>
        setup.ServiceProvider.GetRequiredService<IGameStateService>()
            .GetMatchingCharacters(new Player(0), _ => true, Location.BattleArea, 0, []);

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

    private record Arranged(LuaPuzzleMockCreator Setup, GameCharacterId FirstId, GameCharacterId SecondId, GameCardId DnaCardId);

    private static async Task<Arranged> ArrangeAsync(Colour firstColour, Colour secondColour)
    {
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var dnaScript = await EmbeddedScripts.ReadAsync("DNA-001.lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        puzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        Card Digimon(Colour colour, int level, int name) => new()
        {
            SetId = "BT1-001", CardType = CardTypes.Digimon, CharacterColour = colour, Level = level, CardName = name, PlayCost = (short) level, Dp = level * 1000,
        };

        // A Level 2 base card with a Level 3 card digivolved onto it, so each character has a top card and a digivolution card.
        GameCharacterId CreateStackedCharacter(Colour colour, int baseName, int topName)
        {
            var baseCardId = puzzleHandler.AddCardToLocation(player, Digimon(colour, 2, baseName), Location.BattleArea | Location.TopCard);
            var characterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);
            var topCardId = puzzleHandler.AddCardToLocation(player, Digimon(colour, 3, topName), Location.Hand);
            Assert.True(characterService.AddAsTopCard(characterId, topCardId));
            return characterId;
        }

        var firstId = CreateStackedCharacter(firstColour, FirstBaseName, FirstTopName);
        var secondId = CreateStackedCharacter(secondColour, SecondBaseName, SecondTopName);

        var dna = new Card { SetId = DnaNumber, CardType = CardTypes.Digimon, CharacterColour = Colour.Red, Level = 4, CardName = DnaCardName, PlayCost = 6, Dp = 6000 };
        var dnaCardId = puzzleHandler.AddCardToLocation(player, dna, Location.Hand);

        await setup.LuaScriptRuntime.InitialiseAsync(initialiseScript, new Dictionary<string, string> { { DnaNumber, dnaScript } });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(dnaCardId, DnaNumber);
        return new Arranged(setup, firstId, secondId, dnaCardId);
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
