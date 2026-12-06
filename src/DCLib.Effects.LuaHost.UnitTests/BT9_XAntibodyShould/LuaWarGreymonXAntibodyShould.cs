namespace DCLib.Effects.LuaHost.UnitTests.BT9_XAntibodyShould;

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

public class LuaWarGreymonXAntibodyShould
{
    private const string WarGreymonNumber = "BT9-016";
    private const string MagnamonNumber = "BT9-044";
    private const int WarGreymonName = 100;
    private const int XAntibodyName = 101;
    private const int MagnamonName = 103;

    [Fact]
    public async Task WarGreymonFinishesAnAttack_MagnamonInterruptIsOfferedBeforeDeletionConcludes()
    {
        // Developer requirement: WarGreymon X Antibody is controlled by the turn player and attacks.
        // Its end-of-attack deletion triggers against the opponent's Magnamon X Antibody. Magnamon's
        // immediate effect must be offered to the opponent before the deletion concludes, so that it can move itself
        // to security and prevent its character from being deleted.
        //
        // Magnamon's interrupt is the only immediate ability in the window, and it is optional. A lone ability is not
        // chosen from a list, so its offer is the opponent's yes/no prompt. The turn player's end-of-attack trigger is
        // a mandatory triggered ability, so it is chosen through the ability prompt.
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var warGreymonScript = await EmbeddedScripts.ReadAsync(WarGreymonNumber + ".lua");
        var magnamonScript = await EmbeddedScripts.ReadAsync(MagnamonNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        puzzleHandler.InitializeDuelPuzzle();

        var warGreymonCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card
            {
                SetId = WarGreymonNumber,
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                Level = 6,
                CardName = WarGreymonName,
                PlayCost = 12,
                Dp = 12000,
            },
            Location.BattleArea | Location.TopCard);
        var warGreymonCharacterId = puzzleHandler.CreateCharacterOnField(
            turnPlayer,
            warGreymonCardId,
            Location.BattleArea);
        puzzleHandler.AddCardToCharacter(
            new Card
            {
                SetId = "X-ANTIBODY",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                Level = 5,
                CardName = XAntibodyName,
                PlayCost = 0,
                Dp = 1000,
            },
            warGreymonCharacterId,
            Location.DigivolutionCard);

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
                Dp = 1000,
            },
            Location.BattleArea | Location.TopCard);
        var magnamonCharacterId = puzzleHandler.CreateCharacterOnField(
            opponent,
            magnamonCardId,
            Location.BattleArea);

        await setup.LuaScriptRuntime.InitialiseAsync(
            initialiseScript,
            new Dictionary<string, string>
            {
                [WarGreymonNumber] = warGreymonScript,
                [MagnamonNumber] = magnamonScript,
            });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(warGreymonCardId, WarGreymonNumber);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(magnamonCardId, MagnamonNumber);

        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        // Every prompt the players are given, in the order they happen.
        var abilityChoicePlayers = new List<Player>();
        var yesNoPlayers = new List<Player>();
        var promptOrder = new List<(string Prompt, Player Player)>();
        var magnamonWasPresentWhenInterruptWasOffered = false;

        setup.MockGameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: Arg.Any<bool>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var player = callInfo.ArgAt<Player>(0);
                abilityChoicePlayers.Add(player);
                promptOrder.Add(("ChooseAbility", player));
                return Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First());
            });
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(callInfo =>
            {
                var player = callInfo.ArgAt<Player>(0);
                yesNoPlayers.Add(player);
                promptOrder.Add(("ChooseYesNo", player));
                if (player == opponent)
                {
                    // This is the public state boundary immediately before the opponent decides on Magnamon's
                    // interrupt: the pending deletion has not yet removed its target.
                    magnamonWasPresentWhenInterruptWasOffered =
                        characterService.IsLocation(magnamonCharacterId, Location.BattleArea)
                        && characterService.GetDp(magnamonCharacterId) == 1000;
                }

                return Task.FromResult(true);
            });
        
        setup.MockGameMessageService
            .ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var candidates = callInfo.ArgAt<IEnumerable<GameCharacterId>>(1).ToList();
                promptOrder.Add(("ChooseCharacter", callInfo.ArgAt<Player>(0)));
                return Task.FromResult<GameCharacterId?>(
                    candidates.Contains(magnamonCharacterId) ? magnamonCharacterId : candidates.First());
            });

        var attackDeclared = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                if (attackDeclared)
                {
                    return actions.OfType<PassTurnAction>().First();
                }

                var attack = actions.OfType<AttackAction>()
                    .FirstOrDefault(action => action.AttackerId == warGreymonCharacterId && action.AttackTargetId is null);
                if (attack is null)
                {
                    return actions.OfType<PassTurnAction>().First();
                }

                attackDeclared = true;
                return attack;
            });

        for (var i = 0; i < 50 && !yesNoPlayers.Contains(opponent); i++)
        {
            await puzzleHandler.HandleAsync();
        }

        var prompts = string.Join(", ", promptOrder.Select(p => $"{p.Prompt}({p.Player})"));
        Assert.True(attackDeclared, "WarGreymon X Antibody should have attacked.");
        Assert.True(
            abilityChoicePlayers.Contains(turnPlayer),
            $"The end-of-attack deletion trigger should have been chosen by the turn player. Prompts: {prompts}");
        Assert.True(
            yesNoPlayers.Contains(opponent),
            $"Magnamon X Antibody's interrupt should have been offered to the opponent. Prompts: {prompts}");
        Assert.True(
            promptOrder.IndexOf(("ChooseAbility", turnPlayer)) < promptOrder.IndexOf(("ChooseYesNo", opponent)),
            $"The end-of-attack deletion should activate before Magnamon X Antibody's immediate interrupt. Prompts: {prompts}");
        Assert.True(
            magnamonWasPresentWhenInterruptWasOffered,
            "Magnamon X Antibody should still be on the field when its interrupt is offered.");
    }
}