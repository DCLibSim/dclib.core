namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.ManualAbility;
using Abstractions.Services.AbilityService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Mocking;
using NSubstitute;

public class ManualAbilityActivationShould
{
    [Fact]
    public async Task ActivateNormalAbilityRegisteredToCharacterExecutesOperation()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize duel and create a character with a top card
        puzzleHandler.InitializeDuelPuzzle();
        var topCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "X",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), topCard, Location.BattleArea);

        // Create activated ability registered to the character
        var activated = false;
        var abilityId = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            activated = true;
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, characterId);

        // Make sure we're in Main phase action step
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.GetRequiredService<IGameStateRepository>().IncrementPhaseStep();

        IEnumerable<IGameStateAction>? offered = null;
        mockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                offered = ci.ArgAt<IEnumerable<IGameStateAction>>(1);
                var act = offered.OfType<ManualAbilityAction>().FirstOrDefault(a => a.AbilityId == abilityId) as IGameStateAction;
                return Task.FromResult(act ?? new PassTurnAction());
            });

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - operation should have executed and changed memory
        Assert.Contains(offered!, a => a is ManualAbilityAction act && act.AbilityId == abilityId);
        Assert.True(activated, "Activated ability's operation should have executed");
    }

    [Fact]
    public async Task ActivateInheritedAbilityRegisteredToCardButHandledByCharacter()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var mockGameMessageService = setup.MockGameMessageService;

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        puzzleHandler.InitializeDuelPuzzle();
        var topCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "T",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var underCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "T-UNDER",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), topCard, Location.BattleArea);

        // Place the underCard as a digivolution card underneath the top card so Inherited modifier applies
        characterRepository.AddTopDigivolutionCard(characterId, underCard);

        // Ability is registered to the under-card but has CharacterFromCard.Inherited modifier
        var abilityId = abilityService.CreateAbility(underCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Inherited);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, player, _, _, _, _, _) =>
        {
            gameStateRepository.AddMemory(player, 4);
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, underCard);

        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.GetRequiredService<IGameStateRepository>().IncrementPhaseStep();

        IEnumerable<IGameStateAction>? offered = null;
        mockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                offered = ci.ArgAt<IEnumerable<IGameStateAction>>(1);
                var act = offered.OfType<ManualAbilityAction>().FirstOrDefault(a => a.AbilityId == abilityId) as IGameStateAction;
                return Task.FromResult(act ?? new PassTurnAction());
            });

        // Act
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Contains(offered!, a => a is ManualAbilityAction act && act.AbilityId == abilityId);
        Assert.Equal(4, gameStateRepository.GetMemory(new Player(0)));
    }

    [Fact]
    public async Task ActivateLinkedAbilityWhenCardIsLinkedToCharacter()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var mockGameMessageService = setup.MockGameMessageService;

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        puzzleHandler.InitializeDuelPuzzle();
        var topCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "L1",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var linkedCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "L2",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), topCard, Location.BattleArea);

        // Add linked card to the character so CharacterFromCard.Link will match
        characterRepository.AddLinkedCard(characterId, linkedCard);

        var abilityId = abilityService.CreateAbility(linkedCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Link);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, player, _, _, _, _, _) =>
        {
            gameStateRepository.AddMemory(player, 5);
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, linkedCard);

        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.GetRequiredService<IGameStateRepository>().IncrementPhaseStep();

        IEnumerable<IGameStateAction>? offered = null;
        mockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                offered = ci.ArgAt<IEnumerable<IGameStateAction>>(1);
                var act = offered.OfType<ManualAbilityAction>().FirstOrDefault(a => a.AbilityId == abilityId) as IGameStateAction;
                return Task.FromResult(act ?? new PassTurnAction());
            });

        // Act
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Contains(offered!, a => a is ManualAbilityAction act && act.AbilityId == abilityId);
        Assert.Equal(5, gameStateRepository.GetMemory(new Player(0)));
    }

    [Fact]
    public async Task DoesNotOfferManualAbilityWhenConditionIsFalse()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var mockGameMessageService = setup.MockGameMessageService;

        var abilityService = setup.GetRequiredService<IAbilityService>();
        setup.GetRequiredService<IGameStateRepository>();

        puzzleHandler.InitializeDuelPuzzle();
        var topCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "C1",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), topCard, Location.BattleArea);

        var activated = false;
        var abilityId = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        // Set Condition to false - manual offering currently respects Condition
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => false);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, player, _, _, _, _, _) =>
        {
            activated = true;
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, characterId);

        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.GetRequiredService<IGameStateRepository>().IncrementPhaseStep();

        IEnumerable<IGameStateAction>? offered = null;
        mockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                offered = ci.ArgAt<IEnumerable<IGameStateAction>>(1);
                var act = offered.OfType<ManualAbilityAction>().FirstOrDefault(a => a.AbilityId == abilityId) as IGameStateAction;
                return Task.FromResult(act ?? new PassTurnAction());
            });

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - Condition is respected, so operation should not have executed
        Assert.DoesNotContain(offered!, a => a is ManualAbilityAction act && act.AbilityId == abilityId);
        Assert.False(activated, "Activated ability's operation should not have executed when Condition is false");
    }

    [Fact]
    public void ProvidesAbilityEvenIfActivationNotExplicitlySet()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var manualAbilityService = setup.GetRequiredService<IManualAbilityService>();

        puzzleHandler.InitializeDuelPuzzle();
        var topCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "NA",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), topCard, Location.BattleArea);

        var abilityId = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        // Do NOT set Activation (defaults to a predicate that returns true)
        abilityService.SetOperation(abilityId, (_, player, _, _, _, _, _) =>
        {
            setup.GetRequiredService<IGameStateRepository>().AddMemory(player, 7);
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, characterId);

        // Act
        var active = manualAbilityService.GetActiveManualAbilities(new Player(0));

        // Assert - Activation defaults to a predicate that returns true, so the ability should be offered
        Assert.Contains(abilityId, active.Select(ability => ability.AbilityIdentifier));
    }

    [Fact]
    public async Task ActivationReturningFalseIsStillOfferedAndVisibleInGameMessage()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var mockGameMessageService = setup.MockGameMessageService;

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();

        puzzleHandler.InitializeDuelPuzzle();
        var topCard = puzzleHandler.AddCardToLocation(new Player(0), new Card
        {
            SetId = "AF",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), topCard, Location.BattleArea);

        var abilityId = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        // Activation explicitly returns false - offering should still include the ability
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => false);
        abilityService.SetOperation(abilityId, (_, player, _, _, _, _, _) =>
        {
            gameStateRepository.AddMemory(player, 9);
            return Task.CompletedTask;
        });
        abilityService.RegisterAbility(abilityId, characterId);

        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.GetRequiredService<IGameStateRepository>().IncrementPhaseStep();

        IEnumerable<IGameStateAction>? offered = null;
        mockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                offered = ci.ArgAt<IEnumerable<IGameStateAction>>(1);
                return Task.FromResult<IGameStateAction>(new PassTurnAction());
            });

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - the offered actions should include an ActivateAbilityAction for our ability
        Assert.NotNull(offered);
        Assert.Contains(offered!, a => a is ManualAbilityAction act && act.AbilityId == abilityId);
    }
}