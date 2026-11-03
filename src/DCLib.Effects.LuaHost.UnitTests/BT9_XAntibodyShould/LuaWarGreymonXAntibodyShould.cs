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

    [Fact(Skip = "Requires a Lua Character and Card Groups for WarGreymon X Antibody to be implemented.")]
    public async Task WarGreymonFinishesAnAttack_MagnamonInterruptIsOfferedBeforeDeletionConcludes()
    {
        // Developer requirement: WarGreymon X Antibody is controlled by the turn player and attacks.
        // Its end-of-attack deletion triggers against the opponent's Magnamon X Antibody. Magnamon's
        // immediate effect must move itself to security and prevent its character from being deleted
        // before the deletion effect concludes.
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var warGreymonScript = await EmbeddedScripts.ReadAsync(WarGreymonNumber + ".lua");
        var magnamonScript = await EmbeddedScripts.ReadAsync(MagnamonNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        puzzleHandler.InitializeDuelPuzzle();

        var warGreymonCard = new Card
        {
            SetId = WarGreymonNumber,
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            Level = 6,
            CardName = WarGreymonName,
            PlayCost = 12,
            DP = 12000,
        };
        var warGreymonCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            warGreymonCard,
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
                Colour = Colour.Red,
                Level = 5,
                CardName = XAntibodyName,
                PlayCost = 0,
                DP = 1000,
            },
            warGreymonCharacterId,
            Location.DigivolutionCard);

        var magnamonCard = new Card
        {
            SetId = MagnamonNumber,
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue | Colour.Yellow,
            Level = 6,
            CardName = MagnamonName,
            PlayCost = 12,
            DP = 1000,
        };
        var magnamonCardId = puzzleHandler.AddCardToLocation(
            opponent,
            magnamonCard,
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
        var abilityChoicePlayers = new List<Player>();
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
                if (player == opponent)
                {
                    // This is the public state boundary immediately before the opponent chooses Magnamon's
                    // interrupt: the pending deletion has not yet removed its target.
                    magnamonWasPresentWhenInterruptWasOffered =
                        characterService.GetDp(magnamonCharacterId) == 1000;
                }

                return Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First());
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

        for (var i = 0; i < 50 && !abilityChoicePlayers.Contains(opponent); i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(attackDeclared, "WarGreymon X Antibody should have attacked.");
        Assert.Contains(turnPlayer, abilityChoicePlayers);
        Assert.Contains(opponent, abilityChoicePlayers);
        Assert.True(
            abilityChoicePlayers.IndexOf(turnPlayer) < abilityChoicePlayers.IndexOf(opponent),
            "The end-of-attack deletion should activate before Magnamon X Antibody's immediate interrupt.");
        Assert.True(magnamonWasPresentWhenInterruptWasOffered);
    }
}
