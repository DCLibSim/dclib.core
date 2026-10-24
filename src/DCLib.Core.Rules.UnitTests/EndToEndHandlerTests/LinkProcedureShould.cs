namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Delegates;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions;
using DCLib.Core.Rules.QueryServices.Characters;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services.Ability;
using DCLib.Core.Rules.StateServices;
using NSubstitute;
using StateServices.AppliedEffect;
using StateServices.TriggeredAbilityStack;

public sealed class LinkProcedureShould
{
    [Fact]
    public async Task LinkBecomesInvalidAfterDigivolution_TrashTheLinkedCard()
    {
        // Requirement: When a digivolution changes a character's top card, trash any linked
        // card whose link condition is no longer satisfied by the new top card.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);

        var (originalTopCard, characterId) = CreateCharacter(
            setup,
            player,
            "LINK-INVALID-BASE",
            3000,
            Colour.Red);
        var character = setup.GetRequiredService<IGameCharacterRepository>().Get(characterId)!;
        var linkedCardId = AddLinkedCard(setup, player, character, "LINK-INVALID-OLD", 1000);
        setup.CreateLinkAbility(
            linkedCardId,
            target: TargetCharacterColour(setup, Colour.Red));
        var newTopCard = AddCardToHand(setup, player, "LINK-INVALID-NEW-TOP", 3000, Colour.Blue);
        var digivolveAbilityId = setup.CreateDigivolveAbility(newTopCard, memoryCost: 0);

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, digivolveAbilityId);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: invalid links are trashed even when the character is not over its link limit.
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(linkedCardId, fieldRepository.GetCardsInTrash(player));
        Assert.Equal(newTopCard, setup.GetRequiredService<IGameCharacterRepository>().Get(characterId)!.TopCard);
        await setup.MockGameMessageService.DidNotReceive().ChooseCard(
            Arg.Any<Player>(),
            Arg.Any<IEnumerable<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MaximumLinksDropWithOneInvalidLink_TrashItWithoutAsking()
    {
        // Requirement: A top-card-granted increase from two links to the default one should
        // automatically trash the one link that no longer satisfies its link condition.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);

        var (originalTopCard, characterId) = CreateCharacter(
            setup,
            player,
            "LINK-MAX-BASE",
            3000,
            Colour.Red);
        RegisterTopCardEffect(
            setup,
            originalTopCard,
            AbilityTypeModifier.Character,
            AppliedEffect.UpdateMaximumLinks,
            1);

        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var character = characterRepository.Get(characterId)!;
        var newTopCard = AddCardToHand(setup, player, "LINK-MAX-NEW-TOP", 3000, Colour.Blue);
        Assert.Equal(2, setup.GetRequiredService<QueryCharacterService>().GetMaximumLinks(character));
        var validLink = AddLinkedCard(setup, player, character, "LINK-MAX-VALID", 1000);
        var invalidLink = AddLinkedCard(setup, player, character, "LINK-MAX-INVALID", 1000);
        setup.CreateLinkAbility(
            validLink,
            target: TargetCharacterColour(setup, Colour.Blue));
        setup.CreateLinkAbility(
            invalidLink,
            target: TargetCharacterColour(setup, Colour.Red));
        Assert.Equal(2, character.LinkedCards.Count);
        Assert.Equal(2, setup.GetRequiredService<QueryCharacterService>()
            .GetMaximumLinks(characterRepository.Get(characterId)!));

        var digivolveAbilityId = setup.CreateDigivolveAbility(newTopCard, memoryCost: 0);
        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, digivolveAbilityId);
        setup.MockGameMessageService
            .ChooseCard(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCardId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<GameCardId?>(
                callInfo.ArgAt<IEnumerable<GameCardId>>(1).First()));

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: the first link is invalid after the top-card change; the other is retained.
        Assert.Contains(validLink, characterRepository.Get(characterId)!.LinkedCards);
        Assert.DoesNotContain(invalidLink, characterRepository.Get(characterId)!.LinkedCards);
        Assert.Contains(invalidLink, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(player));
        await setup.MockGameMessageService.DidNotReceive().ChooseCard(
            Arg.Any<Player>(),
            Arg.Any<IEnumerable<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MaximumLinksDropWithBothLinksValid_AskWhichLinkToTrash()
    {
        // Requirement: If both links still satisfy their conditions when the maximum drops to
        // one, ask the player which one to trash.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);

        var (originalTopCard, characterId) = CreateCharacter(setup, player, "LINK-CHOICE-BASE", 3000);
        RegisterTopCardEffect(
            setup,
            originalTopCard,
            AbilityTypeModifier.Character,
            AppliedEffect.UpdateMaximumLinks,
            1);

        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var character = characterRepository.Get(characterId)!;
        Assert.Equal(2, setup.GetRequiredService<QueryCharacterService>().GetMaximumLinks(character));
        var firstLink = AddLinkedCard(setup, player, character, "LINK-CHOICE-FIRST", 1000);
        var secondLink = AddLinkedCard(setup, player, character, "LINK-CHOICE-SECOND", 1000);
        setup.CreateLinkAbility(firstLink);
        setup.CreateLinkAbility(secondLink);
        Assert.Equal(2, character.LinkedCards.Count);
        Assert.Equal(2, setup.GetRequiredService<QueryCharacterService>()
            .GetMaximumLinks(characterRepository.Get(characterId)!));

        var newTopCard = AddCardToHand(setup, player, "LINK-CHOICE-NEW-TOP", 3000);
        var digivolveAbilityId = setup.CreateDigivolveAbility(newTopCard, memoryCost: 0);
        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, digivolveAbilityId);
        setup.MockGameMessageService
            .ChooseCard(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<GameCardId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var candidates = callInfo.ArgAt<IEnumerable<GameCardId>>(1).ToArray();
                Assert.Equal(2, candidates.Length);
                return Task.FromResult<GameCardId?>(secondLink);
            });

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: the player's selected link is trashed and the other remains attached.
        Assert.Contains(firstLink, characterRepository.Get(characterId)!.LinkedCards);
        Assert.DoesNotContain(secondLink, characterRepository.Get(characterId)!.LinkedCards);
        Assert.Contains(secondLink, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(player));
        await setup.MockGameMessageService.Received(1).ChooseCard(
            player,
            Arg.Any<IEnumerable<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LinkAtCapacityWithMultipleLinks_TrashOneAndLinkTheNewCard()
    {
        // Requirement: Linking at a maximum capacity greater than one trashes one existing
        // link, then attaches the new card without exceeding that maximum.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);

        var (topCard, characterId) = CreateCharacter(setup, player, "LINK-CAPACITY-BASE", 3000);
        RegisterTopCardEffect(
            setup,
            topCard,
            AbilityTypeModifier.Character,
            AppliedEffect.UpdateMaximumLinks,
            1);

        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var character = characterRepository.Get(characterId)!;
        Assert.Equal(2, setup.GetRequiredService<QueryCharacterService>().GetMaximumLinks(character));
        var firstLink = AddLinkedCard(setup, player, character, "LINK-CAPACITY-FIRST", 1000);
        var secondLink = AddLinkedCard(setup, player, character, "LINK-CAPACITY-SECOND", 1000);
        setup.CreateLinkAbility(firstLink);
        setup.CreateLinkAbility(secondLink);
        var newLink = AddCardToHand(setup, player, "LINK-CAPACITY-NEW", 1000);
        var linkAbilityId = setup.CreateLinkAbility(newLink);

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, linkAbilityId);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: the fixture chooses the first existing link when one must be removed.
        var updatedCharacter = characterRepository.Get(characterId)!;
        Assert.DoesNotContain(firstLink, updatedCharacter.LinkedCards);
        Assert.Contains(secondLink, updatedCharacter.LinkedCards);
        Assert.Contains(newLink, updatedCharacter.LinkedCards);
        Assert.Equal(2, updatedCharacter.LinkedCards.Count);
        Assert.Contains(firstLink, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(player));
        Assert.DoesNotContain(newLink, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(player));
    }

    [Fact]
    public async Task LinkTargetIsTamer_DoNotOfferTheProcedure()
    {
        // Requirement: A link procedure cannot target a Tamer.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var (_, tamerCharacterId) = CreateTamerCharacter(setup, player, "LINK-TAMER-TARGET");
        var linkedCard = AddCardToHand(setup, player, "LINK-TAMER-CARD", 1000);
        var abilityId = setup.CreateLinkAbility(linkedCard);

        BeginMainPhase(setup);
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, action =>
            action is ProcedureCardAction procedure
            && procedure.ProcedureAbilityId == abilityId
            && procedure.GameCharacterId == tamerCharacterId);
    }

    [Fact]
    public async Task ProcedureCostBecomesInsufficientBeforeExecution_DoNotLinkCard()
    {
        // Requirement: If the available memory changes after the action is offered, an
        // unaffordable link procedure must not execute.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.SetMemory(player, 10);

        var (_, characterId) = CreateCharacter(setup, player, "LINK-COST-BASE", 3000);
        var linkedCard = AddCardToHand(setup, player, "LINK-COST-CARD", 1000);
        var abilityId = setup.CreateLinkAbility(linkedCard, memoryCost: 3);

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(
            _ => gameStateRepository.SetMemory(player, 2),
            abilityId);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: the action was initially affordable, but it became unaffordable before execution.
        Assert.Empty(setup.GetRequiredService<IGameCharacterRepository>().Get(characterId)!.LinkedCards);
        Assert.Contains(linkedCard, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(player));
        Assert.Equal(2, gameStateRepository.GetMemory(player));
    }

    [Fact]
    public async Task LinkReplacementWouldTemporarilyReduceDp_DoNotRunRulesProcessingMidOperation()
    {
        // Requirement: Replacing a +1000 DP link with a +2000 DP link must not delete a 3000 DP
        // character affected by -3000 DP; the link procedure replaces the old card before rules run.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);

        var (topCard, characterId) = CreateCharacter(setup, player, "LINK-DP-BASE", 3000);
        var characterDpAbility = RegisterCharacterEffect(
            setup,
            topCard,
            characterId,
            AppliedEffect.UpdateDp,
            -3000);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var character = characterRepository.Get(characterId)!;

        var oldLink = AddLinkedCard(setup, player, character, "LINK-DP-OLD", 1000);
        var oldLinkDpAbility = RegisterTopCardEffect(
            setup,
            oldLink,
            AbilityTypeModifier.Link,
            AppliedEffect.UpdateDp,
            1000);
        var newLink = AddCardToHand(setup, player, "LINK-DP-NEW", 1000);
        var newLinkDpAbility = RegisterTopCardEffect(
            setup,
            newLink,
            AbilityTypeModifier.Link,
            AppliedEffect.UpdateDp,
            2000);
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var characterService = setup.GetRequiredService<QueryCharacterService>();
        var initiallyActiveAbilities = appliedEffectService.GetActiveContinuousAbilities()
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();
        Assert.Contains(characterDpAbility, initiallyActiveAbilities);
        Assert.Contains(oldLinkDpAbility, initiallyActiveAbilities);
        Assert.DoesNotContain(newLinkDpAbility, initiallyActiveAbilities);
        Assert.Equal(
            1000,
            characterService.GetDp(characterRepository.Get(characterId)!));

        var linkAbilityId = setup.CreateLinkAbility(newLink, memoryCost: 0);
        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, linkAbilityId);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: if a rules check ran after trashing the old link but before adding the new one,
        // the character would have been deleted at 0 DP.
        var updatedCharacter = characterRepository.Get(characterId);
        Assert.NotNull(updatedCharacter);
        Assert.Equal(newLink, Assert.Single(updatedCharacter.LinkedCards));
        Assert.Contains(characterId, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(player));
        var activeAbilitiesAfterLink = appliedEffectService.GetActiveContinuousAbilities()
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();
        Assert.DoesNotContain(oldLinkDpAbility, activeAbilitiesAfterLink);
        Assert.Contains(characterDpAbility, activeAbilitiesAfterLink);
        Assert.Contains(newLinkDpAbility, activeAbilitiesAfterLink);
        var dpEffectsAfterLink = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.UpdateDp)
            .ToArray();
        Assert.Contains(characterDpAbility, dpEffectsAfterLink.Select(ability => ability.AbilityIdentifier));
        Assert.Contains(newLinkDpAbility, dpEffectsAfterLink.Select(ability => ability.AbilityIdentifier));
        Assert.DoesNotContain(oldLinkDpAbility, dpEffectsAfterLink.Select(ability => ability.AbilityIdentifier));
        Assert.Equal(2000, characterService.GetDp(updatedCharacter));
    }

    [Fact]
    public async Task LinkProcedureSucceeds_TriggerLinkedCardAndCharacterAbilities()
    {
        // Requirement: A successful link triggers both the linked card's [When Linked] ability
        // when that card is the target card, and the character's [When Linked] ability.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(player, 10);

        var (topCard, characterId) = CreateCharacter(setup, player, "LINK-TRIGGER-BASE", 3000);
        var linkedCard = AddCardToHand(setup, player, "LINK-TRIGGER-CARD", 1000);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        var linkedCardAbility = abilityService.CreateAbility(linkedCard);
        abilityService.SetAbilityType(linkedCardAbility, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(linkedCardAbility, AbilityTypeModifier.Link);
        abilityService.SetEvent(linkedCardAbility, TriggerEvent.Linked);
        abilityService.SetLocation(linkedCardAbility, Location.BattleArea);
        abilityService.SetCondition(linkedCardAbility, (_, _, targetCards, _, _, triggerEvent, _, _) =>
            triggerEvent is TriggerEvent.Linked && targetCards.Contains(linkedCard));
        abilityService.SetOperation(linkedCardAbility, (_, _, _, _, _, _, _) => 0);
        abilityService.RegisterAbility(linkedCardAbility, linkedCard);

        var characterAbility = abilityService.CreateAbility(topCard);
        abilityService.SetAbilityType(characterAbility, AbilityType.Triggered);
        abilityService.SetEvent(characterAbility, TriggerEvent.Linked);
        abilityService.SetLocation(characterAbility, Location.BattleArea);
        abilityService.SetCondition(characterAbility, (_, _, _, targetCharacters, _, triggerEvent, _, _) =>
            triggerEvent is TriggerEvent.Linked && targetCharacters.Contains(characterId));
        abilityService.SetOperation(characterAbility, (_, _, _, _, _, _, _) => 0);
        abilityService.RegisterAbility(characterAbility, characterId);

        var linkAbilityId = setup.CreateLinkAbility(linkedCard, memoryCost: 0);
        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, linkAbilityId);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert: both abilities were queued from the Linked event; neither needs a Field modifier.
        var (_, triggeredAbilities) = setup.GetRequiredService<ITriggeredAbilityStackService>()
            .GetTriggeredAbilitiesToActivate();
        var triggeredAbilityIds = triggeredAbilities.Select(ability => ability.AbilityIdentifier).ToArray();
        Assert.Equal(2, triggeredAbilityIds.Length);
        Assert.Contains(linkedCardAbility, triggeredAbilityIds);
        Assert.Contains(characterAbility, triggeredAbilityIds);
        Assert.Equal(AbilityTypeModifier.Link, abilityService.GetAbilityTypeModifier(
            abilityService.GetRegisteredAbilityById(linkedCardAbility)));
        Assert.Equal(AbilityTypeModifier.None, abilityService.GetAbilityTypeModifier(
            abilityService.GetRegisteredAbilityById(characterAbility)));
    }

    [Fact]
    public async Task LinkTargetConditionFails_DoNotOfferTheProcedure()
    {
        // Requirement: A link procedure is unavailable when its target does not satisfy the
        // linked card's target condition, just as an invalid digivolution target is unavailable.
        var setup = PuzzleHandlerMockCreation.Create();
        var player = new Player(0);
        setup.PuzzleHandler.InitializeDuelPuzzle();

        CreateCharacter(setup, player, "LINK-TARGET-BASE", 3000, Colour.Red);
        var linkedCard = AddCardToHand(setup, player, "LINK-TARGET-CARD", 1000);
        var abilityId = setup.CreateLinkAbility(
            linkedCard,
            target: TargetCharacterColour(setup, Colour.Blue));

        BeginMainPhase(setup);
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);

        // Act
        await setup.PuzzleHandler.HandleAsync();

        // Assert
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, action =>
            action is ProcedureCardAction procedure && procedure.ProcedureAbilityId == abilityId);
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) CreateCharacter(
        PuzzleHandlerMockCreation setup,
        Player player,
        string setId,
        int dp,
        Colour colour = Colour.Red)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(
            player,
            CreateDigimon(setId, dp, colour),
            Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) CreateTamerCharacter(
        PuzzleHandlerMockCreation setup,
        Player player,
        string setId)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = setId,
                CardType = CardTypes.Tamer,
                Colour = Colour.Red,
                CardName = 1,
                PlayCost = 0,
                DP = -1,
            },
            Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    private static GameCardId AddCardToHand(
        PuzzleHandlerMockCreation setup,
        Player player,
        string setId,
        int dp,
        Colour colour = Colour.Red)
    {
        return setup.PuzzleHandler.AddCardToLocation(player, CreateDigimon(setId, dp, colour), Location.Hand);
    }

    private static GameCardId AddLinkedCard(
        PuzzleHandlerMockCreation setup,
        Player player,
        GameCharacter character,
        string setId,
        int dp)
    {
        var cardId = AddCardToHand(setup, player, setId, dp);
        var gameCard = setup.GetRequiredService<IGameCardRepository>().Get(cardId)
            ?? throw new InvalidOperationException($"Link card {cardId} was not created.");
        Assert.Equal(1, setup.GetRequiredService<MoveZoneService>().LinkCardsToCharacter([gameCard], character));
        Assert.Contains(
            cardId,
            character.LinkedCards);
        return cardId;
    }

    private static TargetFunc TargetCharacterColour(PuzzleHandlerMockCreation setup, Colour colour)
    {
        var gameCardRepository = setup.GetRequiredService<IGameCardRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        return (_, _, targetCharacter, _, _) =>
        {
            if (!targetCharacter.HasValue)
            {
                return false;
            }

            var character = characterRepository.Get(targetCharacter.Value);
            var topCard = character is null ? null : gameCardRepository.Get(character.TopCard);
            return topCard is not null && topCard.IsColour(colour);
        };
    }

    private static AbilityId RegisterTopCardEffect(
        PuzzleHandlerMockCreation setup,
        GameCardId sourceCard,
        AbilityTypeModifier modifier,
        AppliedEffect effect,
        int value)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(abilityId, modifier);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetEffect(abilityId, effect);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _) => value);
        abilityService.RegisterAbility(abilityId, sourceCard);
        return abilityId;
    }

    private static AbilityId RegisterCharacterEffect(
        PuzzleHandlerMockCreation setup,
        GameCardId sourceCard,
        GameCharacterId characterId,
        AppliedEffect effect,
        int value)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetEffect(abilityId, effect);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _) => value);
        abilityService.RegisterAbility(abilityId, characterId);
        return abilityId;
    }

    private static void BeginMainPhase(PuzzleHandlerMockCreation setup)
    {
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
    }

    private static Card CreateDigimon(string setId, int dp, Colour colour = Colour.Red)
    {
        return new Card
        {
            SetId = setId,
            CardType = CardTypes.Digimon,
            Colour = colour,
            CardName = 1,
            PlayCost = 0,
            DP = dp,
        };
    }
}
