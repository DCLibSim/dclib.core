namespace DCLib.Effects.LuaHost.UnitTests.FinalXrosBladeShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

public class LuaFinalXrosBladeMagnamonShould
{
    private const string FinalXrosBladeNumber = "BT12-100";
    private const string MagnamonNumber = "BT9-044";
    private const int MagnamonName = 103;
    private const int BaseDigimonName = 104;
    private const int ShoutmonName = 120;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FinalXrosBladeDeletesMagnamon_MagnamonIsInSecurityBeforeThePlayerChoosesShoutmon(bool acceptInterrupt)
    {
        // Developer requirement: the turn player uses Final Xros Blade ([Main] Delete 1 of your opponent's Digimon. Then, you
        // may unsuspend 1 of your [Shoutmon X7: Superior Mode] and attack a player with it) on the opponent's Magnamon X
        // Antibody. Magnamon's optional interrupt places its top card in security and prevents the deletion.
        // Expected: when the turn player is asked to choose Shoutmon, the deletion has fully resolved. If Magnamon accepted,
        // its top card is already gone from the character (in security) and the character is still on the field. If it
        // declined, the character is already deleted. The Lua host has no public way to read security, so the top card
        // leaving the character is the observable stand-in for "Magnamon is in security".
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var finalXrosBladeScript = await EmbeddedScripts.ReadAsync(FinalXrosBladeNumber + ".lua");
        var magnamonScript = await EmbeddedScripts.ReadAsync(MagnamonNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        puzzleHandler.InitializeDuelPuzzle();

        var finalXrosBladeCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = FinalXrosBladeNumber, CardType = CardTypes.Option, CharacterColour = Colour.Red, CardName = 130, UseCost = 9 },
            Location.Hand);
        var shoutmonCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card
            {
                SetId = "SHOUTMON-X7",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                Level = 7,
                CardName = ShoutmonName,
                PlayCost = 12,
                Dp = 12000,
            },
            Location.BattleArea | Location.TopCard);
        var shoutmonCharacterId = puzzleHandler.CreateCharacterOnField(turnPlayer, shoutmonCardId, Location.BattleArea);

        // Magnamon X Antibody with a card under it, so placing its top card in security leaves a Digimon on the field.
        var magnamonCardId = puzzleHandler.AddCardToLocation(
            opponent,
            new Card
            {
                SetId = MagnamonNumber,
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue | Colour.Yellow,
                Level = 6,
                CardName = MagnamonName,
                PlayCost = 12,
                Dp = 8000,
            },
            Location.BattleArea | Location.TopCard);
        var magnamonCharacterId = puzzleHandler.CreateCharacterOnField(opponent, magnamonCardId, Location.BattleArea);
        puzzleHandler.AddCardToCharacter(
            new Card
            {
                SetId = "MAGNAMON-BASE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                Level = 5,
                CardName = BaseDigimonName,
                PlayCost = 0,
                Dp = 5000,
            },
            magnamonCharacterId,
            Location.DigivolutionCard);

        await setup.LuaScriptRuntime.InitialiseAsync(
            initialiseScript,
            new Dictionary<string, string>
            {
                [FinalXrosBladeNumber] = finalXrosBladeScript,
                [MagnamonNumber] = magnamonScript,
            });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(finalXrosBladeCardId, FinalXrosBladeNumber);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(magnamonCardId, MagnamonNumber);

        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        // A deleted character is kept in limbo until the next open game state, so it is observed by location, not by existence.
        (bool OnField, int[] Names) MagnamonState() =>
            (characterService.IsLocation(magnamonCharacterId, Location.BattleArea), characterService.GetNames(magnamonCharacterId));

        var optionUsed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                // Using an Option needs no target, so the offered action has no character. Only Final Xros Blade is a procedure here.
                var use = optionUsed
                    ? null
                    : actions.OfType<ProcedureCardAction>().FirstOrDefault();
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
        var yesNoPlayers = new List<Player>();
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(callInfo =>
            {
                yesNoPlayers.Add(callInfo.ArgAt<Player>(0));
                return Task.FromResult(acceptInterrupt);
            });

        // The turn player is asked twice from inside the operation: first which opponent Digimon to delete (Magnamon),
        // then which Shoutmon to attack with. Record what Magnamon looked like at the second prompt.
        var shoutmonChoices = new List<(bool OnField, int[] Names)>();
        setup.MockGameMessageService
            .ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var candidates = callInfo.ArgAt<IEnumerable<GameCharacterId>>(1).ToList();
                if (candidates.Contains(magnamonCharacterId))
                {
                    return Task.FromResult<GameCharacterId?>(magnamonCharacterId);
                }

                Assert.Contains(shoutmonCharacterId, candidates);
                shoutmonChoices.Add(MagnamonState());
                return Task.FromResult<GameCharacterId?>(shoutmonCharacterId);
            });

        for (var i = 0; i < 50 && shoutmonChoices.Count == 0; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(optionUsed, "Final Xros Blade should have been used on Magnamon.");
        Assert.Equal([opponent], yesNoPlayers);
        var (onField, names) = Assert.Single(shoutmonChoices);
        if (acceptInterrupt)
        {
            // Magnamon's top card is already in security: it is no longer on the character, and the card under it is on top.
            Assert.True(onField);
            Assert.Equal([BaseDigimonName], names);
        }
        else
        {
            Assert.False(onField, "Magnamon should already have been deleted.");
        }
    }
}
