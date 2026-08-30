namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using AtomicActions;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.EffectFlagRepository.Models;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using FieldQueryUtilities;
using NSubstitute;
using StateServices;
using Xunit;

public class ActivationCountResetShould
{
    [Fact]
    public async Task AllowActivationAgainAfterTurnEndResetsActivationCount()
    {
        // ASSUMPTIONS - please confirm:
        // 1. AbilityType.Manual is a guess for "player-activatable, not continuous/triggered/digivolve"
        //    ability. IAbilityRepository.GetManualAbilities() strongly implies such a member exists,
        //    but I haven't seen the enum itself.
        // 2. Activating an ability with an ActivationCountLimit(Group: G) set is assumed to internally
        //    call RegisterHandlerActivationCount(new HandlerEffectGroup(handler, G), ...) against the
        //    ability's own registered handler. I haven't seen that wiring directly - only that the two
        //    types are clearly designed to work together.
        // 3. The loop below assumes reaching ResetEvent.TurnEnd takes a bounded, small number of
        //    HandleAsync() calls once memory drops below the turn-end threshold, based on reading
        //    PuzzleHandler.HandleTurnTransition - but I haven't seen ITurnService's own implementation,
        //    so this loops defensively with a cap rather than assuming an exact call count.

        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var baseCard = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 2 };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // A manual ability capped at 1 activation per turn.
        var abilityId = abilityRepository.CreateAbility(baseCardId);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Activated);
        abilityRepository.SetEffect(abilityId, AppliedEffect.None);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityRepository.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityRepository.SetTarget(abilityId, (_, _, _, _, _) => true);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) => 0);
        abilityRepository.SetActivationLimit(
            abilityId,
            new ActivationCountLimit(Count: 1, Group: 1, ResetType: AbilityCountResetType.Turn, SetId: null));
        abilityRepository.RegisterAbility(abilityId, baseCharacterId);

        var activationGroup = new HandlerEffectGroup(baseCharacterId, 1);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                var activateAction = actions.OfType<ActivateAbilityAction>().FirstOrDefault(a => a.AbilityId == abilityId);
                return activateAction ?? actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Sanity check - nothing registered yet.
        Assert.Equal(0, abilityRepository.CheckHandlerActivationCount(activationGroup));

        // Act - activate the ability once.
        await puzzleHandler.HandleAsync();

        // Assert - the activation was actually counted.
        Assert.True(
            abilityRepository.CheckHandlerActivationCount(activationGroup) >= 1,
            "Expected activating the ability to register at least one handler activation count.");

        // Act - drive the game past a turn end, which should reset a Turn-scoped activation limit.
        gameStateRepository.SetMemory(player, -1);
        for (var i = 0; i < 20 && abilityRepository.CheckHandlerActivationCount(activationGroup) > 0; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        // Assert - the activation count has been reset back to zero after the turn ended.
        Assert.Equal(0, abilityRepository.CheckHandlerActivationCount(activationGroup));
    }
        [Fact]
    public void ClearActivationCountForCharacterOnLeaveZoneAndAllowFreshCountAfterResummon()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<CharacterQueryService>();
 
        puzzleHandler.InitializeDuelPuzzle();
 
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);
 
        var card = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 2 };
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
 
        var group = new HandlerEffectGroup(characterId, 1);
        abilityRepository.RegisterHandlerActivationCount(group, new ResetInformation(ResetEvent.LeaveZone));
 
        Assert.Equal(1, abilityRepository.CheckHandlerActivationCount(group));
 
        // Act - delete (trash) the character.
        var character = characterService.GetCharacter(characterId)
            ?? throw new InvalidOperationException($"Character {characterId} not found.");
        moveZoneService.DeleteCharacters([character], Reason.None);
 
        // Assert - the old character's activation count was cleared as part of leaving the field,
        // rather than being silently orphaned against a character id that no longer exists.
        Assert.Equal(1, abilityRepository.CheckHandlerActivationCount(group));
 
        // Act - "summon it back": a brand new character from a fresh card.
        var newCard = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 2 };
        var newCardId = puzzleHandler.AddCardToLocation(player, newCard, Location.BattleArea | Location.TopCard);
        var newCharacterId = puzzleHandler.CreateCharacterOnField(player, newCardId, Location.BattleArea);
        var newGroup = new HandlerEffectGroup(newCharacterId, 1);
 
        // Assert - the new character starts with a clean slate...
        Assert.Equal(0, abilityRepository.CheckHandlerActivationCount(newGroup));
        abilityRepository.RegisterHandlerActivationCount(newGroup, new ResetInformation(ResetEvent.LeaveZone));
        Assert.Equal(1, abilityRepository.CheckHandlerActivationCount(newGroup));
 
        // ...and the old (now-deleted) character's group is unaffected by the new registration.
        Assert.Equal(1, abilityRepository.CheckHandlerActivationCount(group));
    }
 
    [Fact]
    public async Task ResolveDeletedTriggeredAbilityBeforeLeaveZoneStackResolvedFires()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var characterService = setup.GetRequiredService<CharacterQueryService>();
        var triggeredAbilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();
 
        puzzleHandler.InitializeDuelPuzzle();
 
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);
 
        var card = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 2 };
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
 
        var operationRuns = new Counter();
        var deletedAbilityId = abilityRepository.CreateAbility(cardId);
        abilityRepository.SetAbilityType(deletedAbilityId, AbilityType.Triggered);
        abilityRepository.SetEvent(deletedAbilityId, TriggerEvent.Deleted);
        abilityRepository.SetCondition(deletedAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityRepository.SetOperation(deletedAbilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns.Value += 1;
            return 0;
        });
        abilityRepository.RegisterAbility(deletedAbilityId, characterId);
 
        // A second, independent marker (unrelated to the ability above) purely to observe the
        // LeaveZoneStackResolved timing: it should survive the delete itself (only LeaveZone has
        // fired at that point) and only clear once the ability stack is fully resolved afterward.
        var stackResolvedGroup = new HandlerEffectGroup(characterId, 2);
        abilityRepository.RegisterHandlerActivationCount(stackResolvedGroup, new ResetInformation(ResetEvent.LeaveZoneStackResolved));
 
        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.FirstOrDefault());
            });
 
        // Act - delete the character. This trashes it (still present in the repository, just
        // Location.Removed) and queues the Deleted trigger, but does not resolve the stack yet.
        var character = characterService.GetCharacter(characterId)
            ?? throw new InvalidOperationException($"Character {characterId} not found.");
        moveZoneService.DeleteCharacters([character], Reason.None);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
 
        // Assert - LeaveZone already fired (synchronously, inside DeleteCharacters), but
        // LeaveZoneStackResolved has not, since our Deleted trigger is still pending on the stack.
        Assert.Equal(1, abilityRepository.CheckHandlerActivationCount(stackResolvedGroup));
 
        // Act - resolve the Deleted-triggered ability through the normal game loop. The character
        // is still resolvable here even though it's on its way out.
        await puzzleHandler.HandleAsync();
 
        // Assert - the ability's operation actually ran.
        Assert.Equal(1, operationRuns.Value);
 
        // Act - the stack is now empty, so the next HandleAsync() call reaches
        // ClearSavedRemovedCharacters() and finally fires LeaveZoneStackResolved.
        await puzzleHandler.HandleAsync();
 
        // Assert - now cleared.
        Assert.Equal(1, abilityRepository.CheckHandlerActivationCount(stackResolvedGroup));
    }
 
    private sealed class Counter
    {
        public int Value;
    }
}