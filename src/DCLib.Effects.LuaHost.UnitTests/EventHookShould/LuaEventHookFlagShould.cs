namespace DCLib.Effects.LuaHost.UnitTests.EventHookShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

/// <summary>
/// The Event Hook ability type, driven from a Lua card script (EH-001) that registers a flag when a Digimon is deleted.
/// </summary>
/// <remarks>
/// Developer requirement (agreed 2026-11-22): an Event Hook is mandatory and takes no player input. EH-001's hook listens to the Delete trigger with
/// the Field modifier, so it hears every deletion, and registers the flag "a Digimon was deleted this turn" on its controller until the end of the turn
/// (<c>Game.RegisterFlag(player, 1, RESET_END_OF_TURN)</c>).
/// Scenario: the turn player controls EH-001 and a red Digimon, and uses the Option Final Xros Blade (BT12-100) to delete the opponent's Digimon.
/// Expected: the flag is not set before the Option is used, and has been registered once by the next open game state, when the deletion has
/// fully resolved. The hook must not prompt anyone: the only prompts are the ones Final Xros Blade itself makes.
/// Not tested here: that the flag is cleared at the end of the turn. That is covered where the flag API is, in the Core <c>EffectFlagsShould</c>.
/// ASSUMED (not run): that Delete raises <see cref="TriggerEvent.Delete"/> once for one deletion, with the deleted characters as its targets.
/// </remarks>
public class LuaEventHookFlagShould
{
    private const string WatcherNumber = "EH-001";
    private const string FinalXrosBladeNumber = "BT12-100";
    private const uint DeletedFlagGroup = 1;

    [Fact]
    public async Task DigimonIsDeleted_EventHookRegistersTheFlagOnItsController()
    {
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var watcherScript = await EmbeddedScripts.ReadAsync(WatcherNumber + ".lua");
        var finalXrosBladeScript = await EmbeddedScripts.ReadAsync(FinalXrosBladeNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        puzzleHandler.InitializeDuelPuzzle();

        var watcherCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = WatcherNumber, CardType = CardTypes.Digimon, Colour = Colour.Red, Level = 3, CardName = 140, PlayCost = 3, DP = 3000 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(turnPlayer, watcherCardId, Location.BattleArea);

        // Final Xros Blade needs a red Digimon to be used. Shoutmon is only here for that, and for its own [Main] prompt.
        var shoutmonCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = "SHOUTMON-X7", CardType = CardTypes.Digimon, Colour = Colour.Red, Level = 7, CardName = 120, PlayCost = 12, DP = 12000 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(turnPlayer, shoutmonCardId, Location.BattleArea);

        var finalXrosBladeCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = FinalXrosBladeNumber, CardType = CardTypes.Option, Colour = Colour.Red, CardName = 130, UseCost = 9 },
            Location.Hand);

        var victimCardId = puzzleHandler.AddCardToLocation(
            opponent,
            new Card { SetId = "VICTIM", CardType = CardTypes.Digimon, Colour = Colour.Blue, Level = 4, CardName = 141, PlayCost = 4, DP = 4000 },
            Location.BattleArea | Location.TopCard);
        var victimCharacterId = puzzleHandler.CreateCharacterOnField(opponent, victimCardId, Location.BattleArea);

        await setup.LuaScriptRuntime.InitialiseAsync(
            initialiseScript,
            new Dictionary<string, string>
            {
                [WatcherNumber] = watcherScript,
                [FinalXrosBladeNumber] = finalXrosBladeScript,
            });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(watcherCardId, WatcherNumber);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(finalXrosBladeCardId, FinalXrosBladeNumber);

        var abilityService = setup.ServiceProvider.GetRequiredService<IAbilityService>();
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        // What the game looked like at each open game state: the flag, and whether the victim was still on the field.
        var openStates = new List<(int Flag, bool VictimOnField)>();
        var optionUsed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                openStates.Add((
                    abilityService.GetEffectFlag(turnPlayer, DeletedFlagGroup),
                    characterService.IsLocation(victimCharacterId, Location.BattleArea)));

                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var use = optionUsed ? null : actions.OfType<ProcedureCardAction>().FirstOrDefault();
                if (use is null)
                {
                    return actions.OfType<PassTurnAction>().First();
                }

                optionUsed = true;
                return use;
            });
        setup.MockGameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: Arg.Any<bool>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));
        var yesNoPrompts = 0;
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(_ =>
            {
                yesNoPrompts++;
                return Task.FromResult(true);
            });
        // Final Xros Blade asks which opponent's Digimon to delete, then which Shoutmon to attack with. Take the first of each.
        setup.MockGameMessageService
            .ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<GameCharacterId?>(callInfo.ArgAt<IEnumerable<GameCharacterId>>(1).First()));

        for (var i = 0; i < 50 && openStates.Count < 2; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(optionUsed, "Final Xros Blade should have been used.");
        Assert.True(openStates.Count >= 2, "The game should have returned to an open state after the Option resolved.");

        var before = openStates[0];
        Assert.Equal(0, before.Flag);
        Assert.True(before.VictimOnField, "The victim should be on the field before the Option is used.");

        var after = openStates[1];
        Assert.False(after.VictimOnField, "Final Xros Blade should have deleted the opponent's Digimon.");
        Assert.Equal(1, after.Flag);
        Assert.Equal(0, abilityService.GetEffectFlag(opponent, DeletedFlagGroup));
        Assert.Equal(0, yesNoPrompts);
    }
}
