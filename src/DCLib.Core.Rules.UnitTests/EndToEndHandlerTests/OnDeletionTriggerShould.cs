namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.GameMessageService.Types;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DerivedAbilityServices.Activate;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using Mocking;
using NSubstitute;
using Rules.Repositories.GameFieldRepository;
using Rules.Repositories.GameStateRepository;
using Xunit;

/// <summary>
/// Coverage for [On Deletion] (TriggerEvent.Deleted) triggered abilities, across different
/// registration targets (top card / inherited digivolution card / character directly) and the
/// Field-modifier variant, including source cards moving before trigger resolution.
/// </summary>
public class OnDeletionTriggerShould
{
    /// <summary>Registers a minimal TriggerEvent.Deleted ability whose operation increments <paramref name="operationRuns" />.</summary>
    private static AbilityId RegisterDeletedAbility(
        IAbilityService abilityRepository,
        GameCardId source,
        AbilityHandler handler,
        AbilityTypeModifier modifier,
        Counter operationRuns)
    {
        var abilityId = abilityRepository.CreateAbility(source);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Triggered);
        if (modifier != AbilityTypeModifier.None)
        {
            abilityRepository.SetAbilityTypeModifier(abilityId, modifier);
        }

        abilityRepository.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns.Value += 1;
            return Task.FromResult(0);
        });
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    [Fact]
    public async Task ForceActivateOnDeletionWhileDigimonIsInBattleArea()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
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

        var cardId = puzzleHandler.AddCardToLocation(
            player,
            card,
            Location.BattleArea | Location.TopCard);

        var characterId = puzzleHandler.CreateCharacterOnField(
            player,
            cardId,
            Location.BattleArea);

        var deletionEffectRuns = new Counter();
        var deletionAbilityId = RegisterDeletedAbility(
            abilityRepository,
            cardId,
            cardId,
            AbilityTypeModifier.Character,
            deletionEffectRuns);

        // Activating Ability.
        var activatorEffectRuns = new Counter();
        var activatorAbilityId = abilityRepository.CreateAbility(cardId);
        abilityRepository.SetAbilityType(activatorAbilityId, AbilityType.Manual);
        abilityRepository.SetAbilityTypeModifier(activatorAbilityId, AbilityTypeModifier.Character);
        abilityRepository.SetLocation(activatorAbilityId, Location.BattleArea);
        abilityRepository.SetOperation(
            activatorAbilityId,
            async (_, _, _, _, _, _, _) =>
            {
                activatorEffectRuns.Value++;

                // Trigger the on deletion ability.
                var registeredAbility = queryAbilityService.GetRegisteredAbilityById(deletionAbilityId);
                await activateAbilityService.ActivateAbility(registeredAbility);
                return 0;
            });
        abilityRepository.RegisterAbility(activatorAbilityId, cardId);
        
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
        Assert.Equal(1, deletionEffectRuns.Value);
        Assert.Equal(Location.BattleArea, gameFieldRepository.GetCharacterLocation(characterId));
    }

    [Fact]
    public async Task TriggerAndActivateWhenRegisteredDirectlyToTopCard()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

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
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);

        var operationRuns = new Counter();
        RegisterDeletedAbility(abilityRepository, cardId, cardId, AbilityTypeModifier.Character, operationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        await moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Equal(1, operationRuns.Value);
    }

    [Fact]
    public async Task TriggerAndActivateAsInheritedEffectFromDigivolutionCard()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Digivolve directly via MoveZoneService, bypassing the full player-action flow, so
        // baseCardId becomes a digivolution (lower stack) card and topCardId becomes the new top.
        var topCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var topCardId = puzzleHandler.AddCardToLocation(player, topCard, Location.Hand);
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        var topGameCard = cardQueryService.GetCardById(topCardId);
        moveZoneService.DigivolveCharacter(character, topGameCard);

        var operationRuns = new Counter();
        RegisterDeletedAbility(abilityRepository, baseCardId, baseCardId, AbilityTypeModifier.Inherited, operationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act - re-fetch the character, since digivolving may have changed its state.
        var digivolvedCharacter = characterService.GetCharacter(characterId)
                                  ?? throw new InvalidOperationException($"Character {characterId} not found after digivolving.");
        await moveZoneService.DeleteCharacters([digivolvedCharacter], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Equal(1, operationRuns.Value);
    }

    [Fact]
    public async Task TriggerAndActivateAsInheritedEffectWhenSourceCardLeavesTrashBeforeResolution()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        var topCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var topCardId = puzzleHandler.AddCardToLocation(player, topCard, Location.Hand);
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        moveZoneService.DigivolveCharacter(character, cardQueryService.GetCardById(topCardId));

        var operationRuns = new Counter();
        var abilityId = RegisterDeletedAbility(
            abilityRepository,
            baseCardId,
            baseCardId,
            AbilityTypeModifier.Inherited,
            operationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var digivolvedCharacter = characterService.GetCharacter(characterId)
                                  ?? throw new InvalidOperationException($"Character {characterId} not found after digivolving.");
        await moveZoneService.DeleteCharacters([digivolvedCharacter], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await moveZoneService.AddToHand([cardQueryService.GetCardById(baseCardId)], Reason.Effect);

        var (_, pendingAbilities) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();

        // Assert - the inherited source may leave the trash before the ability resolves.
        Assert.Contains(abilityId, pendingAbilities.Select(ability => ability.AbilityIdentifier));
        await puzzleHandler.HandleAsync();
        Assert.Equal(1, operationRuns.Value);
    }

    [Fact]
    public async Task TriggerAndActivateAsLinkEffectWhenSourceCardLeavesTrashBeforeResolution()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var topCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var topCardId = puzzleHandler.AddCardToLocation(player, topCard, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, topCardId, Location.BattleArea);

        var linkedCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var linkedCardId = puzzleHandler.AddCardToLocation(player, linkedCard, Location.Hand);
        Assert.True(characterRepository.AddLinkedCard(characterId, linkedCardId));

        var operationRuns = new Counter();
        var abilityId = RegisterDeletedAbility(
            abilityRepository,
            linkedCardId,
            linkedCardId,
            AbilityTypeModifier.Link,
            operationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        await moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await moveZoneService.AddToHand([cardQueryService.GetCardById(linkedCardId)], Reason.Effect);

        var (_, pendingAbilities) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();

        // Assert - the linked source may leave the trash before the ability resolves.
        Assert.Contains(abilityId, pendingAbilities.Select(ability => ability.AbilityIdentifier));
        await puzzleHandler.HandleAsync();
        Assert.Equal(1, operationRuns.Value);
    }

    [Fact]
    public async Task FailToActivateInheritedEffectWhenTopCardLeavesTrashBeforeResolution()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        var topCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var topCardId = puzzleHandler.AddCardToLocation(player, topCard, Location.Hand);
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        moveZoneService.DigivolveCharacter(character, cardQueryService.GetCardById(topCardId));

        var operationRuns = new Counter();
        var abilityId = RegisterDeletedAbility(
            abilityRepository,
            baseCardId,
            baseCardId,
            AbilityTypeModifier.Inherited,
            operationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var digivolvedCharacter = characterService.GetCharacter(characterId)
                                  ?? throw new InvalidOperationException($"Character {characterId} not found after digivolving.");
        await moveZoneService.DeleteCharacters([digivolvedCharacter], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await moveZoneService.AddToHand([cardQueryService.GetCardById(topCardId)], Reason.Effect);

        var (_, pendingAbilities) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();

        // Assert - the trigger remains selectable, but cannot activate without its top card.
        Assert.Contains(abilityId, pendingAbilities.Select(ability => ability.AbilityIdentifier));
        await puzzleHandler.HandleAsync();
        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task FailToActivateLinkEffectWhenTopCardLeavesTrashBeforeResolution()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var topCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var topCardId = puzzleHandler.AddCardToLocation(player, topCard, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, topCardId, Location.BattleArea);

        var linkedCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var linkedCardId = puzzleHandler.AddCardToLocation(player, linkedCard, Location.Hand);
        Assert.True(characterRepository.AddLinkedCard(characterId, linkedCardId));

        var operationRuns = new Counter();
        var abilityId = RegisterDeletedAbility(
            abilityRepository,
            linkedCardId,
            linkedCardId,
            AbilityTypeModifier.Link,
            operationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        await moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await moveZoneService.AddToHand([cardQueryService.GetCardById(topCardId)], Reason.Effect);

        var (_, pendingAbilities) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();

        // Assert - the trigger remains selectable, but cannot activate without its top card.
        Assert.Contains(abilityId, pendingAbilities.Select(ability => ability.AbilityIdentifier));
        await puzzleHandler.HandleAsync();
        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task TriggerAndActivateWhenRegisteredDirectlyToCharacter()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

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
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);

        var operationRuns = new Counter();
        var abilityId = RegisterDeletedAbility(abilityRepository, cardId, characterId, AbilityTypeModifier.None, operationRuns);
        abilityRepository.SetResetInformation(abilityId, ResetEvent.LeaveZoneStackResolved);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        await moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Equal(1, operationRuns.Value);
    }

    [Fact]
    public async Task FailToActivateButRemainSelectableWhenTopCardLeavesTrashBeforeResolution()
    {
        // HIGH-RISK / SPECULATIVE TEST - flagging heavily rather than presenting with confidence:
        // 1. I found no confirmed public API for moving a card *out* of the trash. I'm resolving
        //    IGameFieldRepository directly and calling MoveCard, bypassing MoveZoneService's business
        //    rules entirely - purely to force the test scenario, not because I believe this is how a
        //    real game action would do it.
        // 2. I don't know whether "fails to activate" is enforced via SetLocation(abilityId, Location),
        //    or some other mechanism entirely. I've set SetLocation(topCardAbilityId, Location.Trash)
        //    as my best guess of what would gate this.
        // 3. I don't know whether "fails to activate" means ActivateTriggeredAbility silently no-ops,
        //    returns false, or throws - the assertion below only checks the operation didn't run and
        //    that no exception escaped. If activation is actually expected to throw for this case,
        //    the Act step needs to change to Assert.ThrowsAsync or similar instead.
        // 4. I don't know how to assert "can be selected" beyond checking the ability id is still
        //    present in GetTriggeredAbilitiesToActivate() before resolution - there may be a more
        //    specific selectability check I'm missing.

        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var cardService = setup.GetRequiredService<IQueryCardService>();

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
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);

        var topCardOperationRuns = new Counter();
        var characterOperationRuns = new Counter();

        var topCardAbilityId = RegisterDeletedAbility(abilityRepository, cardId, cardId, AbilityTypeModifier.Character, topCardOperationRuns);
        RegisterDeletedAbility(abilityRepository, cardId, characterId, AbilityTypeModifier.None, characterOperationRuns);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                var chosen = abilities.Contains(topCardAbilityId) ? topCardAbilityId : abilities.FirstOrDefault();
                return Task.FromResult<AbilityId?>(chosen);
            });

        // Act - delete the character, then move the top card out of the trash before resolving.
        var character = characterService.GetCharacter(characterId);
        await moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();

        // TODO: Change this to use the MoveZoneService's other public methods to return to hand.
        var topCard = cardService.GetCardById(cardId);
        await moveZoneService.AddToHand([topCard], Reason.Effect);

        var (_, pendingAbilities) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();
        var pendingAbilityIds = pendingAbilities.Select(a => a.AbilityIdentifier).ToList();

        // Assert - still triggered/selectable even though the card has since left the trash.
        Assert.Contains(topCardAbilityId, pendingAbilityIds);

        await puzzleHandler.HandleAsync();

        // Assert - did not actually activate.
        Assert.Equal(0, topCardOperationRuns.Value);
    }

    [Fact]
    public async Task FailToActivateFieldModifierDeleteEffectForBattleAreaLocation()
    {
        // Also speculative: I have confirmed precedent for AbilityTypeModifier.Field on Continuous
        // abilities (via AppliedEffectService), but not on Triggered abilities, so this test's setup
        // (registering to the player, with SetLocation + SetTarget) is my best-effort guess at the
        // equivalent pattern rather than a confirmed one.

        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var sourceCard = new Card
        {
            SetId = "BT1-999",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 99,
            PlayCost = 1,
            Dp = 1000,
        };
        var sourceCardId = puzzleHandler.AddCardToLocation(player, sourceCard, Location.Hand);

        var card = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);

        var operationRuns = new Counter();
        var abilityId = abilityRepository.CreateAbility(sourceCardId);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityRepository.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityRepository.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityRepository.SetLocation(abilityId, Location.BattleArea);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityRepository.SetTarget(abilityId, (_, _, character, _, _) => character == characterId);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns.Value += 1;
            return Task.FromResult(0);
        });
        abilityRepository.RegisterAbility(abilityId, player);

        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Act
        var character = characterService.GetCharacter(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} not found.");
        await moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        await puzzleHandler.HandleAsync();

        // Assert
        Assert.Equal(0, operationRuns.Value);
    }
}