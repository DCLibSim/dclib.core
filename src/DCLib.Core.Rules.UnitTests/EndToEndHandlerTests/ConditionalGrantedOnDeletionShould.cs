namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.AppliedEffect;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Services.AbilityService;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Cards;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// Scenarios modelled on BT4-006 Xiaomon: an inherited continuous effect that grants an [On Deletion]
/// style triggered ability to its Digimon only while its controller has 10 or more cards in their trash.
/// The granted ability is deliberately a plain "count operation runs" trigger: these tests are about
/// how deletion interacts with an ability that was GRANTED by a continuous effect, not about Retaliation.
/// </summary>
/// <remarks>
/// Rulings (official Q&amp;A Q1153 / Q1154, and comprehensive rules 15-8-3-5, 15-4-4-3, 15-13-3):
/// <list type="bullet">
/// <item>The condition is judged at the moment of deletion: the trash must already hold 10+ cards.</item>
/// <item>Cards sent to the trash BY the deletion (including the granting card) do not count towards that.</item>
/// <item>Once granted at deletion, the trigger stays pending even if the trash later drops below 10.</item>
/// <item>The pending trigger belongs to the Digimon's TOP card; if that card leaves the trash first, the trigger can't activate.</item>
/// </list>
/// Written as failing-allowed scenario tests: they state the developer's expected behaviour, not what the engine does today.
/// </remarks>
public class ConditionalGrantedOnDeletionShould
{
    private const int TrashThreshold = 10;

    [Fact]
    public async Task ActivateGrantedDeletionAbilityWhenTrashHasTenCardsAtDeletion()
    {
        // Developer requirement: with 10 cards in the trash, the granting card (Xiaomon) grants the deletion ability,
        // so deleting the Digimon triggers and activates it once.
        var scenario = CreateScenario(trashCardCount: TrashThreshold);

        await scenario.DeleteCharacterAsync();
        await scenario.ResolveAbilityStackAsync();

        Assert.Equal(1, scenario.OperationRuns.Value);
    }

    [Fact]
    public async Task NotTriggerGrantedDeletionAbilityWhenTrashHasFewerThanTenCardsAtDeletion()
    {
        // Developer requirement: with fewer than 10 cards in the trash (here 5), the deletion ability is never
        // granted, so deleting the Digimon does not trigger it.
        var scenario = CreateScenario(trashCardCount: 5);

        await scenario.DeleteCharacterAsync();
        await scenario.ResolveAbilityStackAsync();

        Assert.Equal(0, scenario.OperationRuns.Value);
    }

    [Fact]
    public async Task NotTriggerGrantedDeletionAbilityWhenTheDeletionItselfPushesTrashToTenOrMore()
    {
        // Developer requirement (official Q1153): 9 cards in the trash, so the ability is not granted when the
        // Digimon is deleted. The three stack cards then land in the trash (9 -> 12), but the granting card is in
        // the trash by then, so the ability must NOT trigger after the fact.
        var scenario = CreateScenario(trashCardCount: TrashThreshold - 1);

        await scenario.DeleteCharacterAsync();
        Assert.True(scenario.TrashCount() >= TrashThreshold, "Precondition: the deletion should push the trash to 10 or more.");
        await scenario.ResolveAbilityStackAsync();

        Assert.Equal(0, scenario.OperationRuns.Value);
    }

    [Fact]
    public async Task ActivateGrantedDeletionAbilityWhenTrashDropsBelowTenAfterDeletionBeforeResolution()
    {
        // Developer requirement (official Q1154): 10 cards in the trash when the Digimon is deleted, so the ability
        // triggers. Before it resolves, an effect removes cards so the trash is below 10. The ability was granted
        // at deletion and carries its state over (rule 15-13-3), so it still activates.
        var scenario = CreateScenario(trashCardCount: TrashThreshold);

        await scenario.DeleteCharacterAsync();
        await scenario.RemoveFillerCardsFromTrashAsync(count: 6);
        Assert.True(scenario.TrashCount() < TrashThreshold, "Precondition: the trash should now be below 10.");

        await scenario.ResolveAbilityStackAsync();

        Assert.Equal(1, scenario.OperationRuns.Value);
    }

    [Fact]
    public async Task NotActivateGrantedDeletionAbilityWhenTopCardLeavesTrashBeforeResolution()
    {
        // Developer requirement: the granted trigger is pending for the Digimon's TOP card (not for Xiaomon, and
        // not for the card directly above Xiaomon). With 10 cards in the trash the ability triggers on deletion, but
        // if the top card leaves the trash before resolution the trigger can no longer activate (15-8-3-5, 15-4-4-3).
        // It stays in the pending list (selectable) but its operation never runs.
        var scenario = CreateScenario(trashCardCount: TrashThreshold);

        await scenario.DeleteCharacterAsync();
        await scenario.MoveTopCardToHandAsync();

        Assert.Contains(scenario.GrantedAbilityId, scenario.PendingAbilityIds());
        await scenario.ResolveAbilityStackAsync();

        Assert.Equal(0, scenario.OperationRuns.Value);
    }

    [Fact]
    public async Task ActivateGrantedDeletionAbilityWhenOnlyTheCardAboveXiaomonLeavesTrashBeforeResolution()
    {
        // Developer requirement: control for the top-card case above. Only the MIDDLE card (the one directly above
        // Xiaomon) leaves the trash. The TOP card is still in the trash, so the pending trigger is unaffected.
        var scenario = CreateScenario(trashCardCount: TrashThreshold);

        await scenario.DeleteCharacterAsync();
        await scenario.MoveMiddleCardToHandAsync();

        Assert.Contains(scenario.GrantedAbilityId, scenario.PendingAbilityIds());
        await scenario.ResolveAbilityStackAsync();

        Assert.Equal(1, scenario.OperationRuns.Value);
    }

    private static Scenario CreateScenario(int trashCardCount)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();

        puzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Trash filler cards, so the trash size at deletion is exactly what each scenario needs.
        var fillerCardIds = new List<GameCardId>();
        for (var i = 0; i < trashCardCount; i++)
        {
            fillerCardIds.Add(puzzleHandler.AddCardToLocation(
                player,
                new Card { SetId = $"FILLER-{i}", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 900 + i, PlayCost = 1, Dp = 1000 },
                Location.Trash));
        }

        // Stack: Xiaomon (base, Egg) -> middle card (directly above Xiaomon) -> top card.
        var xiaomonCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "BT4-006", CardType = CardTypes.DigiEgg, CharacterColour = Colour.Purple, CardName = 1, PlayCost = 0 },
            Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, xiaomonCardId, Location.BattleArea);

        var middleCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "TEST-MIDDLE", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 2, PlayCost = 2, Dp = 2000 },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(characterRepository.Get(characterId)!, cardQueryService.GetCardById(middleCardId)));

        var topCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "TEST-TOP", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 3, PlayCost = 3, Dp = 4000 },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(characterRepository.Get(characterId)!, cardQueryService.GetCardById(topCardId)));
        Assert.Equal(topCardId, characterRepository.Get(characterId)!.TopCard);

        // The ability that gets granted: a plain deletion trigger (stands in for Retaliation).
        // Created but NOT registered, so it only exists on the character once the continuous effect grants it.
        var operationRuns = new Counter();
        var grantedTemplateId = abilityService.CreateAbility(xiaomonCardId);
        abilityService.SetAbilityType(grantedTemplateId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(grantedTemplateId, AbilityTypeModifier.Granted);
        abilityService.SetEvent(grantedTemplateId, TriggerEvent.Deleted);
        abilityService.SetCondition(grantedTemplateId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(grantedTemplateId, (_, _, _, _, _, _, _) =>
        {
            operationRuns.Value++;
            return Task.FromResult(0);
        });

        // Xiaomon's inherited continuous effect: while the controller has 10+ cards in trash, grant the ability to its Digimon.
        var grantingAbilityId = abilityService.CreateAbility(xiaomonCardId);
        abilityService.SetAbilityType(grantingAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(grantingAbilityId, AbilityTypeModifier.Inherited | AbilityTypeModifier.Field);
        abilityService.SetLocation(grantingAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(grantingAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(grantingAbilityId, AppliedEffect.GrantAbilities);
        abilityService.SetCondition(grantingAbilityId, (_, _, _, _, _, _, _) =>
            gameFieldRepository.GetCardsInTrash(player).Count() >= TrashThreshold);
        abilityService.SetTarget(grantingAbilityId, (_, _, character, _, _) => character == characterId);
        abilityService.SetValue(grantingAbilityId, (_, _, _, _, _, _) => 1);
        abilityRepository.SetLabelObject(grantingAbilityId, grantedTemplateId.ToGuid());
        abilityService.RegisterAbility(grantingAbilityId, xiaomonCardId);

        // Refresh continuous abilities, then find the granted copy (only present when the condition currently holds).
        appliedEffectService.GetActiveContinuousAbilities();
        var grantedAbilityId = queryAbilityService
            .GetAbilitiesRegisteredToHandler(characterId, AbilityType.Triggered)
            .Where(ability => ability.AbilityType == AbilityType.Triggered
                && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted))
            .Select(ability => (AbilityId?) ability.AbilityIdentifier)
            .FirstOrDefault();

        if (trashCardCount >= TrashThreshold)
        {
            Assert.NotNull(grantedAbilityId);
        }
        else
        {
            Assert.Null(grantedAbilityId);
        }

        // Every ability prompt is answered with the first option.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        return new Scenario(
            setup,
            player,
            characterId,
            topCardId,
            middleCardId,
            fillerCardIds,
            grantedAbilityId ?? default,
            operationRuns);
    }

    private sealed class Scenario(
        PuzzleHandlerMockCreation setup,
        Player player,
        GameCharacterId characterId,
        GameCardId topCardId,
        GameCardId middleCardId,
        List<GameCardId> fillerCardIds,
        AbilityId grantedAbilityId,
        Counter operationRuns)
    {
        public Counter OperationRuns { get; } = operationRuns;

        /// <summary>The granted deletion ability. Default (empty) when the trash was under 10 at setup.</summary>
        public AbilityId GrantedAbilityId { get; } = grantedAbilityId;

        public int TrashCount() => setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(player).Count();

        public async Task DeleteCharacterAsync()
        {
            var characterService = setup.GetRequiredService<DerivedQueryServices.Characters.IQueryCharacterService>();
            var character = characterService.GetCharacter(characterId)
                            ?? throw new InvalidOperationException($"Character {characterId} not found.");
            await setup.GetRequiredService<MoveZoneService>().DeleteCharacters([character], Reason.None);
            setup.GetRequiredService<ITriggeredAbilityStackService>().AddTriggerClusterToAbilityStack();
        }

        public async Task RemoveFillerCardsFromTrashAsync(int count)
        {
            var cardQueryService = setup.GetRequiredService<IQueryCardService>();
            var cards = fillerCardIds.Take(count).Select(cardQueryService.GetCardById).ToList();
            await setup.GetRequiredService<MoveZoneService>().AddToHand(cards, Reason.Effect);
        }

        public Task MoveTopCardToHandAsync() => MoveToHandAsync(topCardId);

        public Task MoveMiddleCardToHandAsync() => MoveToHandAsync(middleCardId);

        public IEnumerable<AbilityId> PendingAbilityIds() =>
            setup.GetRequiredService<ITriggeredAbilityStackService>()
                .GetTriggeredAbilitiesToActivate()
                .Abilities
                .Select(ability => ability.AbilityIdentifier);

        public async Task ResolveAbilityStackAsync() => await setup.PuzzleHandler.HandleAsync();

        private async Task MoveToHandAsync(GameCardId cardId)
        {
            var cardQueryService = setup.GetRequiredService<IQueryCardService>();
            await setup.GetRequiredService<MoveZoneService>().AddToHand([cardQueryService.GetCardById(cardId)], Reason.Effect);
        }
    }
}