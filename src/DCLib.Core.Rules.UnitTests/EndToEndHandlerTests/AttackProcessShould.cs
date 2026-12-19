namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Services.GameStateService;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedAbilityServices.Activate;
using DerivedQueryServices.Characters;
using DCLib.Core.Rules.GameHandlers;
using GameplayServices.Attack;
using Mocking;
using NSubstitute;

public sealed class AttackProcessShould
{
    

    [Fact]
    public async Task ForceActivateOnDeletionWhileDigimonIsInBattleArea()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var activateAbilityService = setup.GetRequiredService<IAbilityActivateService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var card = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };

        var (characterId, cardId) = puzzleHandler.AddCharacterOnField(player, card, Location.BattleArea);

        var securityEffectRuns = new Counter();
        var securityAbilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(securityAbilityId, AbilityType.Security);
        abilityService.SetActivation(securityAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(securityAbilityId, (_, _, _, _, _, _, _, _) =>
        {
            securityEffectRuns.Value++;
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(securityAbilityId, cardId);

        // Activating Ability.
        var activatorEffectRuns = new Counter();
        var activatorAbilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(activatorAbilityId, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(activatorAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(activatorAbilityId, Location.BattleArea);
        abilityService.SetOperation(
            activatorAbilityId,
            (_, _, _, _, _, _, _, _) =>
            {
                activatorEffectRuns.Value++;

                // Trigger the on deletion ability.
                var registeredAbility = queryAbilityService.GetRegisteredAbilityById(securityAbilityId);
                activateAbilityService.ActivateAbility(registeredAbility);
                return Task.FromResult(1);
            });
        abilityService.RegisterAbility(activatorAbilityId, cardId);
        
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.OfType<ManualAbilityAction>()
                           .FirstOrDefault(action => action.AbilityId == activatorAbilityId) as IGameStateAction
                       ?? new PassTurnAction();
            });

        // Act
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Equal(1, activatorEffectRuns.Value);
        Assert.Equal(1, securityEffectRuns.Value);
        Assert.Equal(Location.BattleArea, gameFieldRepository.GetCharacterLocation(characterId));
    }
    
    [Fact]
    public async Task ResolveAttackAgainstCharacter()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        characterRepository.SetSuspended(target.Id, Position.Suspended);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));

        await AssertAttackSteps(setup.PuzzleHandler, setup.GetRequiredService<AttackService>(), [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<AttackService>().GetAttackStep());
    }

    [Fact]
    public async Task TriggerCharacterAttackAbilitiesAtTheirAttackEvents()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);

        var declarationTriggered = false;
        var counterTriggered = false;
        var battleTriggered = false;
        var endOfAttackTriggered = false;
        var declarationAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.AttackDeclaration, () => declarationTriggered = true);
        var counterAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.Counter, () => counterTriggered = true);
        var battleAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.EndOfBattle, () => battleTriggered = true);
        var endOfAttackAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.EndOfAttack, () => endOfAttackTriggered = true);
        var offeredAbilityIds = new List<AbilityId>();
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilityIds = callInfo.ArgAt<IEnumerable<AbilityId>>(1).ToList();
                offeredAbilityIds.AddRange(abilityIds);
                return Task.FromResult<AbilityId?>(abilityIds.First());
            });

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnCharacter(attacker, target));
        for (var i = 0; i < 30 && !endOfAttackTriggered; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.True(declarationTriggered);
        Assert.True(counterTriggered);
        Assert.True(battleTriggered);
        Assert.True(endOfAttackTriggered);
        Assert.Contains(declarationAbilityId, offeredAbilityIds);
        Assert.Contains(counterAbilityId, offeredAbilityIds);
        Assert.Contains(battleAbilityId, offeredAbilityIds);
        Assert.Contains(endOfAttackAbilityId, offeredAbilityIds);
    }

    [Fact]
    public async Task TriggerSecurityRemovedAbilityDuringSecurityCheck()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY",
            CardType = CardTypes.Tamer,
            CharacterColour = Colour.Red,
            CardName = 3,
            PlayCost = 3
        }, Location.Security);

        var securityRemovedTriggered = false;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(new GameCardId());
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityService.SetEvent(abilityId, TriggerEvent.SecurityRemoved);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) =>
        { 
            securityRemovedTriggered = true; 
            return Task.CompletedTask; 
        });
        abilityService.RegisterAbility(abilityId, new Player(1));
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: Arg.Any<bool>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(abilityId));

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnPlayer(attacker, new Player(1)));
        for (var i = 0; i < 30 && !securityRemovedTriggered; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.True(securityRemovedTriggered);
    }

    [Fact]
    public async Task ResetAttackAbilitiesAfterAttackEnds()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilityService.CreateAbility(attacker.TopCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.AttackDeclaration);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.CompletedTask);
        abilityRepository.SetResetInformation(abilityId, new ResetInformation(ResetEvent.AttackEnd, 0));
        abilityService.RegisterAbility(abilityId, attacker.Id);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: Arg.Any<bool>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(abilityId));

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnCharacter(attacker, target));
        Assert.NotNull(abilityRepository.GetRegisteredAbilityById(abilityId));

        for (var i = 0; i < 30 && setup.GetRequiredService<AttackService>().GetAttackStep() is not null; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.Null(abilityRepository.GetRegisteredAbilityById(abilityId));
    }

    [Fact]
    public async Task ActivateCounterAbilityDuringCounterTiming()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);
        var counterCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1),
            new Card
            {
                SetId = "COUNTER",
                CardType = CardTypes.Tamer,
                CharacterColour = Colour.Red,
                CardName = 5,
                PlayCost = 5
            }, Location.Hand);

        var activated = false;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(counterCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Counter);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) =>
        {
            activated = true;
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, counterCardId);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellable: true,
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(abilityId));

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnCharacter(attacker, target));
        await setup.PuzzleHandler.HandleAsync();
        await setup.PuzzleHandler.HandleAsync();

        Assert.True(activated);
        Assert.Equal(AttackStep.Blocker, setup.GetRequiredService<AttackService>().GetAttackStep());
    }

    [Fact]
    public async Task ActivateSecurityAbilityDuringSecurityTiming()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1),
            new Card
            {
                SetId = "SECURITY-EFFECT",
                CardType = CardTypes.Tamer,
                CharacterColour = Colour.Red,
                CardName = 6,
                PlayCost = 6
            }, Location.Security);

        var activated = false;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(securityCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Security);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) =>
        {
            activated = true;
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, securityCardId);

        Assert.True(await setup.GetRequiredService<AttackService>().DeclareAttackOnPlayer(attacker, new Player(1)));
        var gameStateService = setup.GetRequiredService<AttackService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.RevealSecurity
        ]);

        await setup.PuzzleHandler.HandleAsync();

        Assert.True(activated);
        Assert.Equal(AttackStep.SecurityChecksFinished, gameStateService.GetAttackStep());
    }

    [Fact]
    public async Task DeleteAttackerAfterLosingCharacterBattle()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 3000);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        characterRepository.SetSuspended(target.Id, Position.Suspended);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));

        var gameStateService = setup.GetRequiredService<AttackService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Equal(AttackStep.PiercingCheck, gameStateService.GetAttackStep());
        Assert.DoesNotContain(
            attacker.Id,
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
            CharacterColour = Colour.Red,
            CardName = 3,
            PlayCost = 3
        }, Location.Security);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        var gameStateService = setup.GetRequiredService<AttackService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.RevealSecurity,
        ]);

        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.SecurityChecksFinished,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<AttackService>().GetAttackStep());
    }

    [Fact]
    public async Task PerformSecurityBattleAgainstDigimonSecurity()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1),
            new Card
            {
                SetId = "SECURITY-DIGIMON",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 3,
                PlayCost = 3,
                Dp = 1000
            }, Location.Security);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        var gameStateService = setup.GetRequiredService<AttackService>();
        await AssertAttackSteps(setup.PuzzleHandler, gameStateService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.RevealSecurity,
            AttackStep.SecurityBattle
        ]);

        Assert.Equal(attacker.Id, gameStateService.GetAttackState().Attacker);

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
            CharacterColour = Colour.Red,
            CardName = 4,
            PlayCost = 4,
            Dp = 3000
        }, Location.Security);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        var gameStateService = setup.GetRequiredService<AttackService>();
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
            attacker.Id,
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
        characterRepository.SetSuspended(target.Id, Position.Suspended);
        setup.MockGameMessageService.ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(blocker.Id);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));

        await AssertAttackSteps(setup.PuzzleHandler, setup.GetRequiredService<AttackService>(), [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<AttackService>().GetAttackStep());
    }

    [Fact]
    public async Task ResolveBlockedAttackAgainstPlayer()
    {
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var blocker = CreateCharacter(setup, new Player(1), 500);
        AddBlockerEffect(setup, blocker);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));
        setup.MockGameMessageService.ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(blocker.Id);

        await AssertAttackSteps(setup.PuzzleHandler, setup.GetRequiredService<AttackService>(), [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(setup.GetRequiredService<AttackService>().GetAttackStep());
    }

    [Fact]
    public async Task PerformSecurityCheckWhenPiercingIsEnabled()
    {
        // Requirement: an attack on a Digimon proceeds to security checks when piercing got enabled.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY",
            CardType = CardTypes.Tamer,
            CharacterColour = Colour.Red,
            CardName = 3,
            PlayCost = 3
        }, Location.Security);

        var piercingEnabled = false;
        var piercingAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.WinBattle,
            () => piercingEnabled = setup.GetRequiredService<IGameStateService>().EnablePiercing());
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(piercingAbilityId));

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));
        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck
        ]);

        // Resolve the ability triggered by winning the battle.
        await setup.PuzzleHandler.HandleAsync();
        Assert.True(piercingEnabled);

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.RevealSecurity,
            AttackStep.SecurityChecksFinished
        ]);
        Assert.Equal(1, attackService.GetAttackSecurityCheckCount());
        Assert.Contains(
            securityCardId,
            setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(new Player(1)));

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(attackService.GetAttackStep());
    }

    [Fact]
    public async Task PerformSecurityCheckWhenAttackTargetIsChangedToPlayer()
    {
        // Requirement: an effect switches an attack on a Digimon to the player, so security is checked instead of battling.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY",
            CardType = CardTypes.Tamer,
            CharacterColour = Colour.Red,
            CardName = 3,
            PlayCost = 3
        }, Location.Security);

        var targetChanged = false;
        var redirectAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.AttackDeclaration,
            () => targetChanged = setup.GetRequiredService<IGameStateService>().ChangeAttackTarget(new Player(1)));
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(redirectAbilityId));

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [AttackStep.Counter]);

        // Resolve the ability triggered by declaring the attack.
        await setup.PuzzleHandler.HandleAsync();
        Assert.True(targetChanged);

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Blocker,
            AttackStep.RevealSecurity,
            AttackStep.SecurityChecksFinished
        ]);
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Equal(1, attackService.GetAttackSecurityCheckCount());
        Assert.Contains(securityCardId, gameFieldRepository.GetCardsInTrash(new Player(1)));
        Assert.Contains(target.Id, gameFieldRepository.GetCharactersInBattleArea(new Player(1)));

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(attackService.GetAttackStep());
    }

    [Fact]
    public async Task BattleTheNewTargetWhenAttackTargetIsChangedFromPlayer()
    {
        // Requirement: an effect switches an attack on the player to an unsuspended Digimon, which is battled; security is untouched.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(new Player(1), new Card
        {
            SetId = "SECURITY",
            CardType = CardTypes.Tamer,
            CharacterColour = Colour.Red,
            CardName = 3,
            PlayCost = 3
        }, Location.Security);

        var targetChanged = false;
        var redirectAbilityId = CreateTriggeredAbility(setup, attacker, TriggerEvent.AttackDeclaration,
            () => targetChanged = setup.GetRequiredService<IGameStateService>().ChangeAttackTarget(target.Id));
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(redirectAbilityId));

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [AttackStep.Counter]);

        // Resolve the ability triggered by declaring the attack.
        await setup.PuzzleHandler.HandleAsync();
        Assert.True(targetChanged);

        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Blocker,
            AttackStep.Battle,
            AttackStep.PiercingCheck,
            AttackStep.EndOfAttack,
            AttackStep.AttackCleanup
        ]);
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(target.Id, gameFieldRepository.GetCharactersInBattleArea(new Player(1)));
        Assert.Equal(0, attackService.GetAttackSecurityCheckCount());
        Assert.DoesNotContain(securityCardId, gameFieldRepository.GetCardsInTrash(new Player(1)));

        await setup.PuzzleHandler.HandleAsync();
        Assert.Null(attackService.GetAttackStep());
    }

    [Fact]
    public async Task SuspendBlockerWhenItBlocksAttackOnPlayer()
    {
        // Requirement: a character that blocks is suspended as it blocks.
        // The blocker has more DP than the attacker, so it is still on the field to inspect after the attack.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var blocker = CreateCharacter(setup, new Player(1), 3000);
        AddBlockerEffect(setup, blocker);
        SetBlockerChoice(setup, blocker.Id);
        var attackService = setup.GetRequiredService<AttackService>();
        var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();
        Assert.Equal(Position.Unsuspended, queryCharacterService.GetCharacter(blocker.Id).Suspended);

        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));
        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle
        ]);

        // The blocker became the attack target and is suspended now that it has blocked.
        Assert.Equal(blocker.Id, attackService.GetAttackState().Target);
        Assert.Equal(Position.Suspended, queryCharacterService.GetCharacter(blocker.Id).Suspended);

        // The blocker stays suspended for the rest of the attack.
        await RunAttackToCompletion(setup, attackService);
        Assert.Contains(
            blocker.Id,
            setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(new Player(1)));
        Assert.Equal(Position.Suspended, queryCharacterService.GetCharacter(blocker.Id).Suspended);
    }

    [Fact]
    public async Task SuspendBlockerWhenItBlocksAttackOnCharacter()
    {
        // Requirement: a character that blocks is suspended as it blocks, also when the attack was declared on a Digimon.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        var blocker = CreateCharacter(setup, new Player(1), 3000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);
        AddBlockerEffect(setup, blocker);
        SetBlockerChoice(setup, blocker.Id);
        var attackService = setup.GetRequiredService<AttackService>();
        var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();

        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));
        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle
        ]);

        Assert.Equal(blocker.Id, attackService.GetAttackState().Target);
        Assert.Equal(Position.Suspended, queryCharacterService.GetCharacter(blocker.Id).Suspended);
    }

    [Fact]
    public async Task OnlySuspendTheChosenBlockerWhenSeveralCharactersCanBlock()
    {
        // Requirement: only the character that actually blocks is suspended, not the other characters that could have blocked.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var chosenBlocker = CreateCharacter(setup, new Player(1), 3000);
        var otherBlocker = CreateCharacter(setup, new Player(1), 4000);
        AddBlockerEffect(setup, chosenBlocker);
        AddBlockerEffect(setup, otherBlocker);
        SetBlockerChoice(setup, chosenBlocker.Id);
        var attackService = setup.GetRequiredService<AttackService>();
        var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();

        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));
        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle
        ]);

        Assert.Equal(Position.Suspended, queryCharacterService.GetCharacter(chosenBlocker.Id).Suspended);
        Assert.Equal(Position.Unsuspended, queryCharacterService.GetCharacter(otherBlocker.Id).Suspended);
    }

    [Fact]
    public async Task NotSuspendBlockerWhenThePlayerChoosesNotToBlock()
    {
        // Requirement: a character with <Blocker> that is not used to block is not suspended, and the attack is not redirected to it.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var blocker = CreateCharacter(setup, new Player(1), 3000);
        AddBlockerEffect(setup, blocker);
        SetBlockerChoice(setup, null);
        var attackService = setup.GetRequiredService<AttackService>();
        var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();

        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));

        // The blocker is chosen when the Blocker step is resolved, so the attack has to move past it (no security, so on to the Player step).
        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Player
        ]);

        // The blocker was offered, so declining is a real choice and not just nobody being able to block.
        await setup.MockGameMessageService.Received(1).ChooseCharacter(
            Arg.Any<Player>(),
            Arg.Is<IEnumerable<GameCharacterId>>(characters => characters.Contains(blocker.Id)),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        Assert.Null(attackService.GetAttackState().Target);
        Assert.Equal(Position.Unsuspended, queryCharacterService.GetCharacter(blocker.Id).Suspended);
    }

    [Fact]
    public async Task NotMoveTheAttackBackToAnEarlierStep()
    {
        // Requirement: an attack can skip steps but never goes back to an earlier one (the only exception is
        // returning to reveal another security, which is covered by the Security Attack tests).
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        var target = CreateCharacter(setup, new Player(1), 1000);
        setup.GetRequiredService<IGameCharacterRepository>().SetSuspended(target.Id, Position.Suspended);
        var attackService = setup.GetRequiredService<AttackService>();

        Assert.True(await attackService.DeclareAttackOnCharacter(attacker, target));
        await AssertAttackSteps(setup.PuzzleHandler, attackService, [
            AttackStep.Counter,
            AttackStep.Blocker,
            AttackStep.Battle
        ]);

        attackService.ProceedToBlockerStep();
        await attackService.ProceedToCounterStep(new Player(0), CancellationToken.None);

        Assert.Equal(AttackStep.Battle, attackService.GetAttackStep());
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public async Task CheckAsManySecurityCardsAsTheSecurityAttackValue(int securityAttackBonus, int expectedSecurityChecks)
    {
        // Requirement: the attacker checks exactly as many security cards as its Security Attack value.
        // A Digimon has Security Attack 1, plus the applied Security Attack effects. The opponent has more security than is needed.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        if (securityAttackBonus != 0)
        {
            AddSecurityAttackEffect(setup, attacker, securityAttackBonus);
        }

        var securityCardIds = AddSecurityCards(setup, new Player(1), 4);
        var attackService = setup.GetRequiredService<AttackService>();
        Assert.Equal(expectedSecurityChecks, setup.GetRequiredService<IQueryCharacterService>().GetSecurityAttack(attacker));

        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));
        var checkedSecurityCards = await RunAttackToCompletion(setup, attackService);

        Assert.Equal(expectedSecurityChecks, checkedSecurityCards);
        var trashedSecurityCards = setup.GetRequiredService<IGameFieldRepository>()
            .GetCardsInTrash(new Player(1))
            .Count(securityCardIds.Contains);
        Assert.Equal(expectedSecurityChecks, trashedSecurityCards);
    }

    [Fact]
    public async Task CheckAllRemainingSecurityWhenSecurityAttackIsHigherThanTheSecurityLeft()
    {
        // Requirement: the attacker cannot check more security cards than exist, so the attack ends once security runs out.
        var setup = CreateAttackSetup();
        var attacker = CreateCharacter(setup, new Player(0), 2000);
        AddSecurityAttackEffect(setup, attacker, 2);
        var securityCardIds = AddSecurityCards(setup, new Player(1), 1);
        var attackService = setup.GetRequiredService<AttackService>();

        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, new Player(1)));
        var checkedSecurityCards = await RunAttackToCompletion(setup, attackService);

        Assert.Equal(1, checkedSecurityCards);
        Assert.Contains(
            securityCardIds.Single(),
            setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(new Player(1)));
    }

    private static PuzzleHandlerMockCreation CreateAttackSetup()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new AbilityId());
        return setup;
    }

    private static GameCharacter CreateCharacter(PuzzleHandlerMockCreation setup, Player player, int power)
    {
        var (characterId, _) = setup.PuzzleHandler.AddCharacterOnField(
            player,
            new Card
            {
                SetId = $"TEST-{power}",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = power,
                PlayCost = 0,
                Dp = power
            },
            Location.BattleArea);
        return setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId);
    }

    private static void AddBlockerEffect(PuzzleHandlerMockCreation setup, GameCharacter blocker)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(blocker.TopCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, AppliedEffect.Block);
        abilityService.SetLocation(abilityId, Location.BattleArea);

        // Applied effects that check whether something applies only count with a value of 1 or more; no value means it does not apply.
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId, blocker.Id);
    }

    private static void AddSecurityAttackEffect(PuzzleHandlerMockCreation setup, GameCharacter attacker, int securityAttackChange)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(attacker.TopCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, AppliedEffect.UpdateSecurityAttack);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => securityAttackChange);
        abilityService.RegisterAbility(abilityId, attacker.Id);
    }

    /// <summary>
    /// Adds Tamer cards to the player's security, so that revealing them does not start a battle.
    /// </summary>
    private static List<GameCardId> AddSecurityCards(PuzzleHandlerMockCreation setup, Player player, int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => setup.PuzzleHandler.AddCardToLocation(player, new Card
            {
                SetId = $"SECURITY-{index}",
                CardType = CardTypes.Tamer,
                CharacterColour = Colour.Red,
                CardName = 100 + index,
                PlayCost = 3
            }, Location.Security))
            .ToList();
    }

    private static void SetBlockerChoice(PuzzleHandlerMockCreation setup, GameCharacterId? chosenBlocker)
    {
        setup.MockGameMessageService.ChooseCharacter(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCharacterId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(chosenBlocker));
    }

    /// <summary>
    /// Drives the declared attack until it ends, and returns the highest number of security checks it reached.
    /// </summary>
    private static async Task<int> RunAttackToCompletion(PuzzleHandlerMockCreation setup, AttackService attackService)
    {
        var securityChecks = 0;
        var iterations = 0;
        while (attackService.GetAttackStep() is not null)
        {
            Assert.True(++iterations <= 60, $"The attack did not end, it is stuck at {attackService.GetAttackStep()}.");
            await setup.PuzzleHandler.HandleAsync();
            securityChecks = Math.Max(securityChecks, attackService.GetAttackSecurityCheckCount() ?? 0);
        }

        return securityChecks;
    }

    private static AbilityId CreateTriggeredAbility(
        PuzzleHandlerMockCreation setup,
        GameCharacter handler,
        TriggerEvent triggerEvent,
        Action operation)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(handler.TopCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, triggerEvent);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => 
        {
            operation();
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, handler.Id);
        return abilityId;
    }

    private static async Task AssertAttackSteps(
        IPuzzleHandler puzzleHandler,
        AttackService attackService,
        IEnumerable<AttackStep> expectedSteps)
    {
        foreach (var expectedStep in expectedSteps)
        {
            await puzzleHandler.HandleAsync();
            Assert.Equal(expectedStep, attackService.GetAttackStep());
        }
    }
}