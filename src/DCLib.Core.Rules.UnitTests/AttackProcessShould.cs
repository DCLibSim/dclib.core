namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services;
using NSubstitute;
using StateServices;

public sealed class AttackProcessShould
{
    [Fact]
    public async Task ResolveAttackAgainstCharacter()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        characterRepository.SetSuspended(target.CharacterIdentifier, Position.Suspended);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnCharacter(attacker, target));

        await AssertAttackSteps(setup.PuzzleHandler, setup.GetRequiredService<IGameStateService>(), [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<IGameStateService>().GetAttackStep());
    }

    [Fact]
    public async Task DeleteAttackerAfterLosingCharacterBattle()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 3000);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        characterRepository.SetSuspended(target.CharacterIdentifier, Position.Suspended);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnCharacter(attacker, target));

        var gameStateService = setup.GetRequiredService<IGameStateService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Equal(AttackStep.PiercingCheck, gameStateService.GetAttackStep());
        Assert.DoesNotContain(
            attacker.CharacterIdentifier,
            setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(new Player(0)));

        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(gameStateService.GetAttackStep());
    }

    [Fact]
    public async Task ResolveAttackAgainstPlayer()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY",
            CardType = CardTypes.Tamer,
            Colour = Colour.Red,
            CardName = 3,
            PlayCost = 3
        }, Location.Security);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        var gameStateService = setup.GetRequiredService<IGameStateService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.RevealSecurity,
            AttackStep.RevealSecurity,
        ]);

        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.SecurityChecksFinished,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<IGameStateService>().GetAttackStep());
    }

    [Fact]
    public async Task PerformSecurityBattleAgainstDigimonSecurity()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY-DIGIMON",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 3,
            PlayCost = 3,
            DP = 1000
        }, Location.Security);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        var gameStateService = setup.GetRequiredService<IGameStateService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.RevealSecurity,
            AttackStep.SecurityBattle
        ]);

        Assert.Same(attacker, gameStateService.GetAttacker());

        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.SecurityChecksFinished,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Contains(
            securityCardId,
            setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(new Player(1)));
        Assert.Null(gameStateService.GetAttackStep());
    }

    [Fact]
    public async Task DeleteAttackerAfterLosingSecurityBattle()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY-DIGIMON",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 4,
            PlayCost = 4,
            DP = 3000
        }, Location.Security);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        var gameStateService = setup.GetRequiredService<IGameStateService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.RevealSecurity
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Equal(AttackStep.SecurityBattle, gameStateService.GetAttackStep());
        await setup.PuzzleHandler.HandleAsync();
        Assert.Equal(AttackStep.SecurityChecksFinished, gameStateService.GetAttackStep());
        Assert.DoesNotContain(
            attacker.CharacterIdentifier,
            setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(new Player(0)));

        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(gameStateService.GetAttackStep());
    }

    [Fact]
    public async Task ResolveBlockedAttackAgainstCharacter()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        var blocker = CreateCharacter(setup, new Player(1), 500);
        AddBlockerEffect(setup, blocker);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        characterRepository.SetSuspended(target.CharacterIdentifier, Position.Suspended);
        setup.MockGameMessageService.ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(blocker.CharacterIdentifier);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnCharacter(attacker, target));

        await AssertAttackSteps(setup.PuzzleHandler, setup.GetRequiredService<IGameStateService>(), [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<IGameStateService>().GetAttackStep());
    }

    [Fact]
    public async Task ResolveBlockedAttackAgainstPlayer()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var blocker = CreateCharacter(setup, new Player(1), 500);
        AddBlockerEffect(setup, blocker);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(attackService.DeclareAttackOnPlayer(attacker, new Player(1)));
        setup.MockGameMessageService.ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(blocker.CharacterIdentifier);

        await AssertAttackSteps(setup.PuzzleHandler, setup.GetRequiredService<IGameStateService>(), [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<IGameStateService>().GetAttackStep());
    }

    private static PuzzleHandlerMockCreation CreateAttackSetup()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                Arg.Any<CancellationToken>())
            .Returns(new AbilityId());
        return setup;
    }

    private static GameCharacter CreateCharacter(PuzzleHandlerMockCreation setup, Player player, int power)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = $"TEST-{power}",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = power,
            PlayCost = 0,
            DP = power
        }, Location.BattleArea | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
        return setup.GetRequiredService<CharacterQueryService>().GetCharacter(characterId);
    }

    private static void AddBlockerEffect(PuzzleHandlerMockCreation setup, GameCharacter blocker)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(blocker.TopCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, AppliedEffect.Block);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.RegisterAbility(abilityId, blocker.CharacterIdentifier);
        setup.GetRequiredService<IAppliedEffectService>().UpdateAppliedEffects();
    }

    private static async Task AssertAttackSteps(
        PuzzleHandler puzzleHandler,
        IGameStateService gameStateService,
        IEnumerable<AttackStep> expectedSteps)
    {
        foreach (var expectedStep in expectedSteps)
        {
            await puzzleHandler.HandleAsync();
            Assert.Equal(expectedStep, gameStateService.GetAttackStep());
        }
    }
}
