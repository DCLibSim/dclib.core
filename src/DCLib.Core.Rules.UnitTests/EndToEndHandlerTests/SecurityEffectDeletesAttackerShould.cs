namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Services.GameStateService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.GameplayServices.Attack;
using Mocking;
using NSubstitute;

/// <summary>
/// An attack on a player whose revealed [Security] effect deletes the attacker: the same scenario as the Lua test
/// <c>LuaFinalXrosBladeSecurityShould</c>, driven here with a C# Security effect so the attack step can be read after every step of the handler.
/// </summary>
/// <remarks>
/// Developer requirement (agreed 2026-11-22): "[Security] Delete 1 of your opponent's Digimon." The opponent's only security card has that effect and the
/// attacker is the only Digimon it can delete. Expected: the attack ends, and the game returns to an open game state for the turn player.
/// The failure message lists the attack step after every step of the handler, so a game that loops shows which steps it repeats.
/// </remarks>
public sealed class SecurityEffectDeletesAttackerShould
{
    private const int MaxSteps = 100;

    [Fact]
    public async Task SecurityEffectDeletesTheAttacker_AttackEnds()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new AbilityId());

        var attackerCardId = setup.PuzzleHandler.AddCardToLocation(
            new Player(0),
            new Card { SetId = "SE-ATTACKER", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 2000 },
            Location.BattleArea | Location.TopCard);
        var attackerId = setup.PuzzleHandler.CreateCharacterOnField(new Player(0), attackerCardId, Location.BattleArea);
        var attacker = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(attackerId);

        var securityCardId = setup.PuzzleHandler.AddCardToLocation(
            new Player(1),
            new Card { SetId = "SE-SECURITY", CardType = CardTypes.Option, Colour = Colour.Red, CardName = 2, UseCost = 1 },
            Location.Security);

        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(securityCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Security);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, async (_, _, _, _, _, _, _) =>
        {
            await gameStateService.DeleteCharacters([attackerId], Reason.Effect);
        });
        abilityService.RegisterAbility(abilityId, securityCardId);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        // Each handler step moves the attack on by one step. Stop as soon as the attack has been cleaned up.
        var steps = new List<string>();
        for (var i = 0; i < MaxSteps; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
            var step = attackService.GetAttackStep();
            steps.Add(step?.ToString() ?? "None");
            if (step is null)
            {
                break;
            }
        }

        Assert.True(
            steps[^1] == "None",
            $"The attack never ended after {steps.Count} handler steps. Attack steps: {string.Join(", ", steps.Take(20))}");
    }
}
