namespace DCLib.Effects.LuaHost.UnitTests.TaiShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

public class LuaTaiPurgeShineShould
{
    private const string TaiNumber = "BT4-094";
    private const string PurgeShineNumber = "BT4-106";
    private const int TaiName = 110;
    private const int PurgeShineName = 111;
    private const int DigimonName = 200;

    [Fact(Skip = "Needs: Option cards offered and used in Rules (UseCardAction), a temporary effect reset at end of turn " +
                 "(reset = RESET_END_OF_TURN), Character.GetController, and tgch passed to trigger conditions as a CharacterGroup.")]
    public async Task PurgeShineDropsOpponentsDigimonToZeroDp_TaiOffersToGainMemoryForTheOpponentsDeletedDigimon()
    {
        // Developer requirement: the turn player uses Purge Shine ([Main] All of your opponent's Digimon get -3000 DP
        // for the turn). The opponent has a 3000 DP Digimon, which drops to 0 DP and is deleted by the rules, and a
        // 5000 DP Digimon, which drops to 2000 DP and survives. The turn player also has a 3000 DP Digimon.
        // Tai (Tamer) triggers: "When an opponent's Digimon is deleted by dropping to 0 DP, you may suspend this Tamer
        // to gain 1 memory." Tai must check that it was specifically an opponent's Digimon that was deleted.
        // Expected: only the opponent's 3000 DP Digimon is deleted, and the turn player (Tai's controller) is asked,
        // once, whether to activate Tai, after the deletion. Purge Shine reached every opponent Digimon, and none of
        // the turn player's. The prompt is declined: this test is about when Tai triggers, not what its operation does.
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var taiScript = await EmbeddedScripts.ReadAsync(TaiNumber + ".lua");
        var purgeShineScript = await EmbeddedScripts.ReadAsync(PurgeShineNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        puzzleHandler.InitializeDuelPuzzle();

        var taiCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = TaiNumber, CardType = CardTypes.Tamer, Colour = Colour.Red, CardName = TaiName, PlayCost = 2 },
            Location.BattleArea);
        var purgeShineCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = PurgeShineNumber, CardType = CardTypes.Option, Colour = Colour.Red, CardName = PurgeShineName, PlayCost = 2 },
            Location.Hand);
        var ownDigimonId = AddDigimon(puzzleHandler, turnPlayer, "OWN-DIGIMON", 3000);
        var weakOpponentDigimonId = AddDigimon(puzzleHandler, opponent, "OPPONENT-WEAK", 3000);
        var strongOpponentDigimonId = AddDigimon(puzzleHandler, opponent, "OPPONENT-STRONG", 5000);

        await setup.LuaScriptRuntime.InitialiseAsync(
            initialiseScript,
            new Dictionary<string, string>
            {
                [TaiNumber] = taiScript,
                [PurgeShineNumber] = purgeShineScript,
            });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(taiCardId, TaiNumber);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(purgeShineCardId, PurgeShineNumber);

        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        // Any ability prompt is answered with the first option.
        setup.MockGameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: Arg.Any<bool>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));

        // Tai is optional ("you may"), so it asks its controller. Record who is asked and whether the Digimon was already gone.
        var yesNoPlayers = new List<Player>();
        var weakOpponentDigimonWasDeletedWhenAsked = false;
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(callInfo =>
            {
                yesNoPlayers.Add(callInfo.ArgAt<Player>(0));
                weakOpponentDigimonWasDeletedWhenAsked = !IsOnField(weakOpponentDigimonId);
                return Task.FromResult(false);
            });

        var optionUsed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var use = optionUsed
                    ? null
                    : actions.OfType<UseCardAction>().FirstOrDefault(action => action.GameCardId == purgeShineCardId);
                if (use is null)
                {
                    return actions.OfType<PassTurnAction>().First();
                }

                optionUsed = true;
                return use;
            });

        for (var i = 0; i < 50 && yesNoPlayers.Count == 0; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(optionUsed, "Purge Shine should have been used.");
        Assert.False(IsOnField(weakOpponentDigimonId), "The opponent's 3000 DP Digimon should have been deleted.");
        Assert.Equal([turnPlayer], yesNoPlayers);
        Assert.True(weakOpponentDigimonWasDeletedWhenAsked, "Tai should trigger after the opponent's Digimon was deleted.");
        Assert.Equal(2000, characterService.GetDp(strongOpponentDigimonId));
        Assert.Equal(3000, characterService.GetDp(ownDigimonId));

        // A deleted character no longer exists, so asking the public API about it throws.
        bool IsOnField(GameCharacterId characterId) =>
            Record.Exception(() => characterService.GetDp(characterId)) is null;
    }

    private static GameCharacterId AddDigimon(PuzzleHandler puzzleHandler, Player player, string setId, int dp)
    {
        var cardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = setId,
                CardType = CardTypes.Digimon,
                Colour = Colour.Blue,
                Level = 4,
                CardName = DigimonName,
                PlayCost = 5,
                DP = dp,
            },
            Location.BattleArea | Location.TopCard);
        return puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
    }
}
