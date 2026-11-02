namespace DCLib.Effects.LuaHost.UnitTests.BT9_XAntibodyShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

public class LuaWarGreymonXAntibodyDigivolveShould
{
    private const string WarGreymonNumber = "BT9-016";
    private const int WarGreymonName = 100;
    private const int OtherName = 104;

    [Fact]
    public async Task WarGreymonXAntibodySpecialDigivolution_OffersOnlyTheMatchingNamedCharacter()
    {
        // Developer requirement: on the turn player's field, a character with the name required by
        // WarGreymon X Antibody's special digivolution filter is eligible even though it does not meet
        // the ordinary colour-and-level condition. A different-named character with the same stats is not.
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var warGreymonScript = await EmbeddedScripts.ReadAsync(WarGreymonNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();

        var matchingCharacterId = AddCharacter(
            puzzleHandler,
            turnPlayer,
            "MATCHING-NAME",
            WarGreymonName);
        var nonMatchingCharacterId = AddCharacter(
            puzzleHandler,
            turnPlayer,
            "OTHER-NAME",
            OtherName);
        var warGreymonCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card
            {
                SetId = WarGreymonNumber,
                CardType = CardTypes.Digimon,
                Colour = Colour.Yellow,
                Level = 6,
                CardName = WarGreymonName,
                PlayCost = 12,
                DP = 1000,
            },
            Location.Hand);

        await setup.LuaScriptRuntime.InitialiseAsync(
            initialiseScript,
            new Dictionary<string, string>
            {
                [WarGreymonNumber] = warGreymonScript,
            });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(warGreymonCardId, WarGreymonNumber);

        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();
        while (gameStateService.GetTurnPhase() != TurnPhase.Main)
        {
            await puzzleHandler.HandleAsync();
        }

        IEnumerable<IGameStateAction>? offeredActions = null;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                offeredActions ??= actions;
                return actions.OfType<PassTurnAction>().First();
            });

        await puzzleHandler.HandleAsync();

        Assert.NotNull(offeredActions);
        Assert.Contains(
            offeredActions,
            action => action is ProcedureCardAction procedure
                      && procedure.GameCharacterId == matchingCharacterId);
        Assert.DoesNotContain(
            offeredActions,
            action => action is ProcedureCardAction procedure
                      && procedure.GameCharacterId == nonMatchingCharacterId);
    }

    private static GameCharacterId AddCharacter(
        PuzzleHandler puzzleHandler,
        Player player,
        string setId,
        int cardName)
    {
        var card = new Card
        {
            SetId = setId,
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            Level = 3,
            CardName = cardName,
            PlayCost = 3,
            DP = 3000,
        };
        var cardId = puzzleHandler.AddCardToLocation(
            player,
            card,
            Location.BattleArea | Location.TopCard);
        return puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
    }
}
