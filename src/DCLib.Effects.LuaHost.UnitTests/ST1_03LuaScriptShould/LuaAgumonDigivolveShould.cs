namespace DCLib.Effects.LuaHost.UnitTests.ST1_03LuaScriptShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

/// <summary>
/// TDD: written against the desired runtime contract, not against what DCLibScriptRuntime does today.
/// Smoke tests of the Lua interpreter path, not of the rules engine.
/// Agumon (ST1-03.lua) registers a Digivolve Procedure from the hand through the shared
/// <c>Digivolve.Register({ colour = RED, level = 2, cost = 0 })</c> utility in Digivolve.lua (loaded by Initialise.lua).
/// The scripts are used exactly as written, so the runtime must provide what they rely on:
/// <c>GetId()</c>, and the target queries <c>target:IsColour(...)</c> and <c>target:IsLevel(...)</c>.
/// The engine is driven through <c>PuzzleHandler.HandleAsync()</c>; what it offers the player is observed
/// at the <c>IGameMessageService</c> boundary. Internal services are not touched.
/// </summary>
public class LuaDigivolveShould
{
    private const string AgumonNumber = "ST1-03";

    // The CardName ids that ArrangeAsync gives the base card and Agumon.
    private const int BaseCardName = 1;
    private const int AgumonCardName = 2;

    [Fact]
    public async Task OfferProcedureForRedLevel2Character()
    {
        var (setup, baseCharacterId) = await ArrangeAsync(baseColour: Colour.Red);
        IEnumerable<IGameStateAction>? offered = null;
        CaptureOfferedActionsOnce(setup, actions => offered = actions);
        
        await ProceedToMainPhase(setup);
        await setup.PuzzleHandler.HandleAsync();

        Assert.NotNull(offered);
        Assert.Contains(offered, action => action is ProcedureCardAction procedure
            && procedure.GameCharacterId == baseCharacterId);
    }

    [Fact]
    public async Task NotOfferProcedureForCharacterOfAnotherColour()
    {
        var (setup, baseCharacterId) = await ArrangeAsync(baseColour: Colour.Blue);
        IEnumerable<IGameStateAction>? offered = null;
        CaptureOfferedActionsOnce(setup, actions => offered = actions);

        await ProceedToMainPhase(setup);
        await setup.PuzzleHandler.HandleAsync();

        // A stub IsColour that always accepts would fail here, so this makes the colour check do real work.
        Assert.NotNull(offered);
        Assert.DoesNotContain(offered, action => action is ProcedureCardAction procedure
            && procedure.GameCharacterId == baseCharacterId);

        // Nothing was digivolved: the character is still the level 2 base card, with nothing underneath it.
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();
        Assert.Equal(BaseCardName, characterService.GetNames(baseCharacterId).Single());
        Assert.Empty(characterService.GetDigivolutionCards(baseCharacterId));
    }

    /// <summary>
    /// Scenario: a red level 2 character is on the field, Agumon (level 3) is in hand, and the player chooses the offered Digivolve Procedure.
    /// Expected: Agumon is the character's new top card (so it is now level 3 and named Agumon), and the old top card is its digivolution card.
    /// The default operation, <c>Digivolve.Operation</c> in Digivolve.lua, does the move through <c>character:Digivolve(card)</c>.
    /// </summary>
    [Fact]
    public async Task DigivolveTheCharacterWhenTheProcedureIsChosen()
    {
        var (setup, baseCharacterId) = await ArrangeAsync(baseColour: Colour.Red);
        CaptureOfferedActionsOnce(setup, _ => { });
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();
        var originalTopCard = characterService.GetTopCard(baseCharacterId);
        var cardService = setup.ServiceProvider.GetRequiredService<ICardService>();

        await ProceedToMainPhase(setup);
        await setup.PuzzleHandler.HandleAsync();

        // Agumon is on top: the character takes on its name and level.
        Assert.NotEqual(originalTopCard, characterService.GetTopCard(baseCharacterId));
        Assert.Equal(AgumonCardName, characterService.GetNames(baseCharacterId).Single());
        Assert.Equal(3, characterService.GetLevel(baseCharacterId));

        // The old top card is now the only digivolution card.
        var digivolutionCards = characterService.GetDigivolutionCards(baseCharacterId);
        Assert.Equal([originalTopCard], digivolutionCards);
        Assert.Equal(BaseCardName, cardService.GetNames(digivolutionCards[0]).Single());
    }

    /// <summary>
    /// ASSUMED: IGameMessageService asks the player to choose from the open actions through a method shaped like
    /// <c>ChooseGameStateAction(Player, IEnumerable&lt;IGameStateAction&gt;, CancellationToken)</c> returning
    /// <c>Task&lt;IGameStateAction?&gt;</c>. Replace with the real name and shape. This is the same job that
    /// <c>CaptureOpenGameStateActionsOnce</c> does for PuzzleHandlerMockCreation in DCLib.Core.Rules.UnitTests.
    /// </summary>
    private static void CaptureOfferedActionsOnce(
        LuaPuzzleMockCreator setup,
        Action<IEnumerable<IGameStateAction>> capture)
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

    /// <summary>
    /// A Level 2 Digimon of the given colour on the field, and the scripted Agumon in hand,
    /// with Agumon's abilities registered from its Lua script.
    /// </summary>
    private static async Task<(LuaPuzzleMockCreator Setup, GameCharacterId BaseCharacterId)> ArrangeAsync(Colour baseColour)
    {
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var agumonScript = await EmbeddedScripts.ReadAsync("ST1-03.lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;

        puzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        
        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = baseColour,
            Level = 2,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        var agumon = new Card
        {
            SetId = AgumonNumber,
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            Level = 3,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var agumonCardId = puzzleHandler.AddCardToLocation(player, agumon, Location.Hand);
        
        var scriptDictionary = new Dictionary<string, string>
        {
            {AgumonNumber, agumonScript}
        };
        await setup.LuaScriptRuntime.InitialiseAsync(initialiseScript, scriptDictionary);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(agumonCardId, AgumonNumber);
        // Assert.True(registered, "ST1-03.lua should have defined a card for ST1-03.");

        return (setup, baseCharacterId);
    }

    private async Task ProceedToMainPhase(LuaPuzzleMockCreator setup)
    {
        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();
        while (gameStateService.GetTurnPhase() != TurnPhase.Main)
        {
            await setup.PuzzleHandler.HandleAsync();
        }
        
        await setup.PuzzleHandler.HandleAsync();
    }
}