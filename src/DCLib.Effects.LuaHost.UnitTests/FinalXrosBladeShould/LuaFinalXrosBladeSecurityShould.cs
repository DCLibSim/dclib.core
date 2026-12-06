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

/// <summary>
/// The Security ability type, driven from the Lua card script BT12-100 (Final Xros Blade) when the card is revealed from security.
/// </summary>
/// <remarks>
/// Developer requirement (agreed 2026-11-22): "[Security] Delete 1 of your opponent's Digimon." The opponent holds Final Xros Blade as a
/// security card, and the turn player attacks the opponent's security with their only Digimon. When the Option is revealed, its Security effect
/// is activated by its controller (the defending player), and deletes the attacker, because the attacker is the only Digimon the defending
/// player's opponent controls.
/// Expected: by the next open game state, the attacker is no longer in the Battle Area.
/// The Security effect is not optional (it is a rule effect with no Optional modifier), so the test does not require any prompt, and
/// answers every prompt it is given.
/// ASSUMED (not run): that the attacker can be deleted by a Security effect mid-attack without the attack stopping the game from reaching an open state.
/// </remarks>
public class LuaFinalXrosBladeSecurityShould
{
    private const string FinalXrosBladeNumber = "BT12-100";

    [Fact]
    public async Task OpponentRevealsFinalXrosBladeInSecurity_AttackerIsDeleted()
    {
        var initialiseScript = await EmbeddedScripts.ReadAsync("Initialise.lua");
        var finalXrosBladeScript = await EmbeddedScripts.ReadAsync(FinalXrosBladeNumber + ".lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        puzzleHandler.InitializeDuelPuzzle();

        var attackerCardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = "ATTACKER", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, Level = 3, CardName = 150, PlayCost = 3, Dp = 5000 },
            Location.BattleArea | Location.TopCard);
        var attackerCharacterId = puzzleHandler.CreateCharacterOnField(turnPlayer, attackerCardId, Location.BattleArea);

        // The opponent's only security card is Final Xros Blade.
        var securityCardId = puzzleHandler.AddCardToLocation(
            opponent,
            new Card { SetId = FinalXrosBladeNumber, CardType = CardTypes.Option, CharacterColour = Colour.Red, CardName = 130, UseCost = 9 },
            Location.Security);

        await setup.LuaScriptRuntime.InitialiseAsync(
            initialiseScript,
            new Dictionary<string, string> { [FinalXrosBladeNumber] = finalXrosBladeScript });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(securityCardId, FinalXrosBladeNumber);

        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        // Every prompt the players are given, in order, so a game that stops or loops can be read from the failure message.
        var trace = new List<string>();
        setup.MockGameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: Arg.Any<bool>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                trace.Add($"ChooseAbility({callInfo.ArgAt<Player>(0)})");
                return Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First());
            });
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(callInfo =>
            {
                trace.Add($"ChooseYesNo({callInfo.ArgAt<Player>(0)})");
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
                trace.Add($"ChooseCharacter({callInfo.ArgAt<Player>(0)})");
                return Task.FromResult<GameCharacterId?>(callInfo.ArgAt<IEnumerable<GameCharacterId>>(1).First());
            });

        // Attack the opponent's security once, then pass at the first open game state after the attack. A deleted character is kept in limbo
        // until the next open game state, so the attacker's location is read there.
        var attackDeclared = false;
        bool? attackerOnFieldAfterAttack = null;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                trace.Add($"ChooseOpenGameStateAction({callInfo.ArgAt<Player>(0)})");
                if (!attackDeclared)
                {
                    var attack = actions.OfType<AttackAction>()
                        .FirstOrDefault(action => action.AttackerId == attackerCharacterId && action.AttackTargetId is null);
                    if (attack is not null)
                    {
                        attackDeclared = true;
                        return attack;
                    }
                }
                else
                {
                    attackerOnFieldAfterAttack ??= OnField(characterService, attackerCharacterId);
                }

                return actions.OfType<PassTurnAction>().First();
            });

        var handled = 0;
        for (; handled < 200 && attackerOnFieldAfterAttack is null; handled++)
        {
            await puzzleHandler.HandleAsync();
        }

        var prompts = string.Join(", ", trace);
        Assert.True(attackDeclared, $"The attacker should have attacked the opponent's security. Prompts: {prompts}");
        Assert.True(
            attackerOnFieldAfterAttack is not null,
            $"The game never returned to an open game state after the attack ({handled} steps handled). Prompts: {prompts}");
        Assert.False(
            attackerOnFieldAfterAttack,
            $"Final Xros Blade's [Security] effect should have deleted the attacker when it was revealed. Prompts: {prompts}");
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
