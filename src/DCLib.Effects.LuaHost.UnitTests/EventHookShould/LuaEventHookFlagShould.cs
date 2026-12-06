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
/// Developer requirement (agreed 2026-11-22): an Event Hook is mandatory and takes no player input, and only registers flags. A flag is registered on a
/// card or a character (<c>card:RegisterFlag(group, reset)</c>, <c>character:RegisterFlag(group, reset)</c>) or on a player
/// (<c>Game.RegisterFlag(player, group, reset)</c>), and read back from the same handler with <c>GetFlag</c>.
/// EH-001 has an Event Hook on the Delete trigger with the Field modifier, so it hears every deletion, and registers one flag on the player, one on its
/// card and one on its character until the end of the turn. It also has a Manual ability whose condition is all three flags, read through the Lua
/// <c>GetFlag</c> functions.
/// Scenario: the turn player controls EH-001 and a red Digimon, and uses the Option Final Xros Blade (BT12-100) to delete the opponent's Digimon.
/// Expected: before the Option is used the Manual ability is not offered and no flag is set. At the next open game state, when the deletion has
/// fully resolved, the Manual ability is offered and each flag has been registered once (read from the engine on the player, the card and the
/// character). The hook must not prompt anyone: the only prompts are the ones Final Xros Blade itself makes.
/// Not tested here: that the flags are cleared at the end of the turn. That is covered where the flag API is, in the Core <c>EffectFlagsShould</c>.
/// ASSUMED (not run): that Delete raises <see cref="TriggerEvent.Deleted"/> once for one deletion, with the deleted characters as its targets;
/// that <c>self:GetHandler()</c> is the character for an ability with the Character modifier (as BT9-044 relies on); and that a Manual ability's
/// condition decides whether it is offered (as the Lua timings tests rely on).
/// </remarks>
public class LuaEventHookFlagShould
{
    private const string WatcherNumber = "EH-001";
    private const string FinalXrosBladeNumber = "BT12-100";
    private const uint PlayerFlagGroup = 1;
    private const uint CardFlagGroup = 2;
    private const uint CharacterFlagGroup = 3;

    [Fact]
    public async Task DigimonIsDeleted_EventHookRegistersFlagsOnPlayerCardAndCharacter()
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
            new Card { SetId = WatcherNumber, CardType = CardTypes.Digimon, CharacterColour = Colour.Red, Level = 3, CardName = 140, PlayCost = 3, Dp = 3000 },
            Location.BattleArea | Location.TopCard);
        var watcherCharacterId = puzzleHandler.CreateCharacterOnField(turnPlayer, watcherCardId, Location.BattleArea);

        // Final Xros Blade needs a red Digimon to be used. Shoutmon is only here for that, and for its own [Main] prompt.
        var shoutmonCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = "SHOUTMON-X7", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, Level = 7, CardName = 120, PlayCost = 12, Dp = 12000 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(turnPlayer, shoutmonCardId, Location.BattleArea);

        var finalXrosBladeCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = FinalXrosBladeNumber, CardType = CardTypes.Option, CharacterColour = Colour.Red, CardName = 130, UseCost = 9 },
            Location.Hand);

        var victimCardId = puzzleHandler.AddCardToLocation(
            opponent,
            new Card { SetId = "VICTIM", CardType = CardTypes.Digimon, CharacterColour = Colour.Blue, Level = 4, CardName = 141, PlayCost = 4, Dp = 4000 },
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

        // What the game looked like at each open game state: whether the Manual ability was offered, the three flags, and whether the victim was still on
        // the field.
        var openStates = new List<(bool ManualOffered, int[] Flags, bool VictimOnField)>();
        var optionUsed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var manual = actions.OfType<ManualAbilityAction>().FirstOrDefault();
                openStates.Add((
                    manual is not null,
                    [
                        abilityService.GetFlag(turnPlayer, PlayerFlagGroup),
                        abilityService.GetFlag(watcherCardId, CardFlagGroup),
                        abilityService.GetFlag(watcherCharacterId, CharacterFlagGroup),
                    ],
                    OnField(characterService, victimCharacterId)));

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

        var (manualOfferedBefore, flagsBefore, victimOnFieldBefore) = openStates[0];
        Assert.Equal([0, 0, 0], flagsBefore);
        Assert.False(manualOfferedBefore, "The Manual ability needs the flags, so it should not be offered before a Digimon is deleted.");
        Assert.True(victimOnFieldBefore, "The victim should be on the field before the Option is used.");

        var (manualOfferedAfter, flagsAfter, victimOnFieldAfter) = openStates[1];
        Assert.False(victimOnFieldAfter, "Final Xros Blade should have deleted the opponent's Digimon.");
        Assert.Equal([1, 1, 1], flagsAfter);
        Assert.True(manualOfferedAfter, "The Event Hook registered the flags, which makes the Manual ability available.");
        Assert.Equal(0, yesNoPrompts);
    }

    // A deleted character is removed entirely by the next open game state, and asking where it is then throws, so a character that is gone is not on the field.
    private static bool OnField(ICharacterService characterService, GameCharacterId characterId)
    {
        try
        {
            return characterService.IsLocation(characterId, Location.BattleArea);
        }
        catch (NullReferenceException)
        {
            return false;
        }
    }
}
