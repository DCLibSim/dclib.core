namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using AbilityStateServices.TriggeredAbilityStack;
using AtomicActions.Memory;
using AtomicActions.Move;
using AbilityActivationService.Activate;
using BaseQueryServices.Abilities;
using BaseQueryServices.Field;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.GameplayServices.Attack;
using DCLib.Core.Rules.GameplayServices.Play;
using DCLib.Core.Rules.InterruptiveHandler;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Characters;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// End-to-end scenarios for a card that has been <b>revealed</b> but has not moved zones yet.
/// </summary>
/// <remarks>
/// Developer requirement (agreed 2026-11-25). A card is revealed when it is:
/// <list type="bullet">
/// <item><description>revealed in Security (the security check),</description></item>
/// <item><description>revealed from the Deck,</description></item>
/// <item><description>revealed from Hand to be played,</description></item>
/// <item><description>"revealed" from the Trash to be played,</description></item>
/// <item><description>revealed from Hand for a procedure (Digivolve, Link, Use Option).</description></item>
/// </list>
/// While a card is revealed:
/// <list type="bullet">
/// <item><description>it is not part of the contents of the zone it is in (not counted in hand, deck, security or trash),</description></item>
/// <item><description>it cannot be targeted (no target-selection query over that zone returns it),</description></item>
/// <item><description>it has NOT moved zones yet, so its location is still the zone it started in and no zone-move event has happened.</description></item>
/// </list>
/// The revealed state lasts until the procedure ends, or until the card is moved beforehand.
/// <para>
/// The tests are deliberately black-box: "revealed" has no representation of its own in the tests. Each scenario is driven
/// through <c>PuzzleHandler</c> (or the play service an effect would call) and a probe, run at the first point the engine
/// lets an ability look at the game while the card is revealed, records what the rest of the engine sees.
/// </para>
/// </remarks>
public class RevealedCardShould
{
    private static readonly Player Player0 = new(0);
    private static readonly Player Player1 = new(1);
    private const int MaxSteps = 100;

    [Fact]
    public async Task RevealedInSecurity_IsNotInSecurityNotTargetableAndStillLocatedInSecurity()
    {
        // Scenario (per developer): the attacker's security check reveals the defender's top security card.
        // Expected: while the card's [Security] effect resolves, the card is not counted in the security stack,
        // cannot be targeted, and has not moved out of Security yet.
        var setup = Create();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new AbilityId());

        var attackerCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Digimon, dp: 2000), Location.BattleArea | Location.TopCard);
        var attackerId = setup.PuzzleHandler.CreateCharacterOnField(Player0, attackerCardId, Location.BattleArea);
        var attacker = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(attackerId);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(Player1, NewCard(CardTypes.Option), Location.Security);
        setup.PuzzleHandler.AddCardToLocation(Player1, NewCard(CardTypes.Option), Location.Security); // A second card that stays unrevealed.
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();
        var securityBefore = queryFieldService.GetMatchingCards(Player0, Location.Unknown, Location.Security).Count();

        var observations = new List<Observation>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(securityCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Security);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            observations.Add(Observe(setup, securityCardId, Location.Security));
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, securityCardId);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, Player1));

        for (var i = 0; i < MaxSteps && attackService.GetAttackStep() is not null; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.Null(attackService.GetAttackStep());
        AssertRevealed(observations, Location.Security);
        // Revealing one security card reduces the security count by exactly one. The other card still counts.
        Assert.Equal(2, securityBefore);
        Assert.All(observations, observation => Assert.Equal(securityBefore - 1, observation.ZoneCount));
        Assert.Contains(securityCardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player1));
        Assert.False(CardLocation(setup, securityCardId).HasFlag(Location.Revealed));
    }

    [Fact]
    public async Task FaceUpSecurityCard_IsNotRevealedAndStillCountsAsSecurity()
    {
        // Scenario (per developer): face-up and revealed are different states. A face-up security card is not a revealed security card.
        // Setup: the opponent has two security cards. The top one is checked (revealed). The second one is face-up.
        // Expected: the face-up card keeps counting as Security and stays targetable, before and while the other card is revealed.
        // Revealing the top card does not change the face-up card, and the revealed card is not turned face-up by being revealed.
        var setup = Create();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(new AbilityId());

        var attackerCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Digimon, dp: 2000), Location.BattleArea | Location.TopCard);
        var attackerId = setup.PuzzleHandler.CreateCharacterOnField(Player0, attackerCardId, Location.BattleArea);
        var attacker = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(attackerId);
        var topSecurityId = setup.PuzzleHandler.AddCardToLocation(Player1, NewCard(CardTypes.Option), Location.Security);
        var faceUpSecurityId = setup.PuzzleHandler.AddCardToLocation(Player1, NewCard(CardTypes.Option), Location.Security);
        MakeFaceUp(setup, faceUpSecurityId);

        var before = Observe(setup, faceUpSecurityId, Location.Security);
        var revealed = new List<Observation>();
        var faceUp = new List<Observation>();
        var revealedCardWasFaceUp = new List<bool>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(topSecurityId);
        abilityService.SetAbilityType(abilityId, AbilityType.Security);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            revealed.Add(Observe(setup, topSecurityId, Location.Security));
            faceUp.Add(Observe(setup, faceUpSecurityId, Location.Security));
            revealedCardWasFaceUp.Add(Get(setup, topSecurityId).IsFaceup);
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, topSecurityId);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, Player1));
        for (var i = 0; i < MaxSteps && attackService.GetAttackStep() is not null; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.True(Get(setup, faceUpSecurityId).IsFaceup);
        Assert.True(before.InZoneContents && before.Targetable);
        AssertRevealed(revealed, Location.Security);
        Assert.NotEmpty(faceUp);
        Assert.All(faceUp, observation =>
        {
            Assert.True(observation.InZoneContents, "A face-up security card is not revealed, so it still counts as Security.");
            Assert.True(observation.Targetable, "A face-up security card is not revealed, so it can still be targeted.");
            Assert.Equal(1, observation.ZoneCount); // Only the face-up card is left in the stack while the top card is revealed.
        });
        Assert.All(revealedCardWasFaceUp, Assert.False);
    }

    [Fact]
    public async Task SecurityEffectThatAddsTheRevealedCardToHand_EndsTheRevealAndMovesTheCardNormally()
    {
        // Scenario (per developer): a revealed security card's [Security] effect adds that card to its owner's hand.
        // Expected: the card is revealed until it moves. Because it moves while revealed, the reveal ends and the move is a normal one:
        // the card is in hand, no longer counts as Security, can now be targeted as a card in hand, the [To Hand] event fires,
        // and its face-up state becomes the default of the new zone (face-down in hand).
        var setup = Create();
        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.MockGameMessageService.ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<IEnumerable<AbilityId>>(1).First());

        var attackerCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Digimon, dp: 2000), Location.BattleArea | Location.TopCard);
        var attackerId = setup.PuzzleHandler.CreateCharacterOnField(Player0, attackerCardId, Location.BattleArea);
        var attacker = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(attackerId);
        var securityCardId = setup.PuzzleHandler.AddCardToLocation(Player1, NewCard(CardTypes.Option), Location.Security);
        SetFaceUp(setup, securityCardId, true); // Opposite of the hand default, so the change is visible.

        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var revealed = new List<Observation>();
        var movedToHand = false;

        var securityAbilityId = abilityService.CreateAbility(securityCardId);
        abilityService.SetAbilityType(securityAbilityId, AbilityType.Security);
        abilityService.SetActivation(securityAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(securityAbilityId, async (_, _, _, _, _, _, _) =>
        {
            revealed.Add(Observe(setup, securityCardId, Location.Security));
            movedToHand = await moveZoneService.AddToHand([Get(setup, securityCardId)], Reason.Effect) == 1;
            return 0;
        });
        abilityService.RegisterAbility(securityAbilityId, securityCardId);

        var toHandEventSeen = false;
        var toHandAbilityId = abilityService.CreateAbility(securityCardId);
        abilityService.SetAbilityType(toHandAbilityId, AbilityType.Triggered);
        abilityService.SetEvent(toHandAbilityId, TriggerEvent.ToHand);
        abilityService.SetLocation(toHandAbilityId, Location.Hand);
        abilityService.SetCondition(toHandAbilityId, (_, _, _, _, _, triggerEvent, _, _) =>
        {
            toHandEventSeen |= triggerEvent is TriggerEvent.ToHand;
            return true;
        });
        abilityService.SetOperation(toHandAbilityId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityService.RegisterAbility(toHandAbilityId, securityCardId);

        var attackService = setup.GetRequiredService<AttackService>();
        Assert.True(await attackService.DeclareAttackOnPlayer(attacker, Player1));
        for (var i = 0; i < MaxSteps && attackService.GetAttackStep() is not null; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.Null(attackService.GetAttackStep());
        AssertRevealed(revealed, Location.Security);
        Assert.True(movedToHand);
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(securityCardId, fieldRepository.GetCardsInHand(Player1));
        Assert.DoesNotContain(securityCardId, fieldRepository.GetCardsInSecurity(Player1));
        Assert.True(CardLocation(setup, securityCardId).HasFlag(Location.Hand));
        Assert.False(CardLocation(setup, securityCardId).HasFlag(Location.Revealed), "Moving a revealed card ends the reveal.");
        Assert.Contains(
            securityCardId,
            setup.GetRequiredService<IQueryFieldService>().GetMatchingCards(Player1, Location.Hand, Location.Unknown).Select(card => card.GlobalId));
        Assert.True(toHandEventSeen, "The card really moved, so [To Hand] happened.");
        Assert.False(Get(setup, securityCardId).IsFaceup, "A card in hand is face-down.");
    }

    [Theory]
    [InlineData(Location.Trash, Location.Hand, false)]
    [InlineData(Location.Trash, Location.Security, false)]
    [InlineData(Location.Hand, Location.Trash, true)]
    [InlineData(Location.Security, Location.Trash, true)]
    public async Task MovingACard_ChangesItsFaceUpStateToTheDefaultOfTheNewZone(Location from, Location to, bool expectedFaceUp)
    {
        // Scenario (per developer): a card's face-up state follows its zone. Hand, Security and Deck are face-down. Trash is face-up.
        // The card starts in the opposite state to its destination's default, so the test fails if the state is simply carried over.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), from);
        SetFaceUp(setup, cardId, !expectedFaceUp);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var card = Get(setup, cardId);

        var moved = to switch
        {
            Location.Hand => await moveZoneService.AddToHand([card]),
            Location.Security => await moveZoneService.AddToSecurity([card]),
            Location.Trash => moveZoneService.TrashCards([card]),
            _ => throw new ArgumentOutOfRangeException(nameof(to), to, "Only Hand, Security and Trash are covered."),
        };

        Assert.Equal(1, moved);
        Assert.True(CardLocation(setup, cardId).HasFlag(to));
        Assert.Equal(expectedFaceUp, Get(setup, cardId).IsFaceup);
    }

    [Fact]
    public void RevealingTheTopCardOfTheDeckAgain_RevealsTheNextCardEachTime()
    {
        // Scenario (per developer): reveal the top card of the deck, then reveal the next top card of the deck.
        // Expected: the second reveal picks a different card, because the first is no longer part of the deck's contents.
        // Each revealed card is still located in the Deck, and the deck count drops by one per reveal.
        var setup = Create();
        var firstId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Deck);
        var secondId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Deck);
        var thirdId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Deck);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();
        GameCardId TopOfDeck() => queryFieldService.GetMatchingCards(Player0, Location.Deck, Location.Unknown).First().GlobalId;
        int DeckCount() => queryFieldService.GetLocationCardCount(Player0, Location.Deck, Location.Unknown);

        var revealedFirst = TopOfDeck();
        Assert.Equal(firstId, revealedFirst);
        Assert.Equal(3, DeckCount());
        Assert.Equal([revealedFirst], moveZoneService.RevealCards([revealedFirst]));

        var revealedSecond = TopOfDeck();
        Assert.NotEqual(revealedFirst, revealedSecond);
        Assert.Equal(secondId, revealedSecond);
        Assert.Equal(2, DeckCount());
        Assert.Equal([revealedSecond], moveZoneService.RevealCards([revealedSecond]));

        var revealedThird = TopOfDeck();
        Assert.Equal(thirdId, revealedThird);
        Assert.DoesNotContain(revealedThird, new[] { revealedFirst, revealedSecond });
        Assert.Equal(1, DeckCount());
        moveZoneService.RevealCards([revealedThird]);

        Assert.Equal(0, DeckCount());
        Assert.Empty(queryFieldService.GetMatchingCards(Player0, Location.Deck, Location.Unknown));
        Assert.Equal(3, queryFieldService.GetMatchingCardsForAppliedEffects(Player0, Location.Deck, Location.Unknown).Count());
        Assert.All(new[] { firstId, secondId, thirdId }, id =>
        {
            Assert.True(CardLocation(setup, id).HasFlag(Location.Deck), "A revealed card has not left the deck.");
            Assert.True(CardLocation(setup, id).HasFlag(Location.Revealed));
        });
        // The deck order is untouched: revealing does not reorder or move anything.
        Assert.Equal([firstId, secondId, thirdId], setup.GetRequiredService<IGameFieldRepository>().GetCardsInDeck(Player0));
    }

    [Theory]
    [InlineData(Location.Deck, Location.Hand)]
    [InlineData(Location.Deck, Location.Security)]
    [InlineData(Location.Deck, Location.Trash)]
    [InlineData(Location.Hand, Location.Security)]
    [InlineData(Location.Hand, Location.Trash)]
    [InlineData(Location.Security, Location.Hand)]
    [InlineData(Location.Security, Location.Trash)]
    [InlineData(Location.Trash, Location.Hand)]
    [InlineData(Location.Trash, Location.Security)]
    public async Task MovingARevealedCard_EndsTheRevealAndTheCardBelongsToTheNewZone(Location from, Location to)
    {
        // Scenario (per developer): a revealed card stays revealed until the procedure ends or the card is moved beforehand.
        // Expected: once a revealed card is moved to another zone, it is no longer revealed. Its location is exactly the new zone,
        // it counts as part of that zone and can be targeted there, the zone it left no longer holds it, and it takes the new zone's face-up default.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), from);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();
        Assert.Equal([cardId], moveZoneService.RevealCards([cardId]));
        Assert.Equal(0, queryFieldService.GetLocationCardCount(Player0, from, Location.Unknown));
        var card = Get(setup, cardId);

        var moved = to switch
        {
            Location.Hand => await moveZoneService.AddToHand([card]),
            Location.Security => await moveZoneService.AddToSecurity([card]),
            Location.Trash => moveZoneService.TrashCards([card]),
            _ => throw new ArgumentOutOfRangeException(nameof(to), to, "Only Hand, Security and Trash are covered."),
        };

        Assert.Equal(1, moved);
        Assert.Equal(to, CardLocation(setup, cardId));
        Assert.False(CardLocation(setup, cardId).HasFlag(Location.Revealed));
        Assert.Equal(1, queryFieldService.GetLocationCardCount(Player0, to, Location.Unknown));
        Assert.Contains(cardId, queryFieldService.GetMatchingCards(Player0, to, Location.Unknown).Select(c => c.GlobalId));
        Assert.Equal(0, queryFieldService.GetLocationCardCount(Player0, from, Location.Unknown));
        Assert.Equal(to is Location.Trash, Get(setup, cardId).IsFaceup);
    }

    [Fact]
    public async Task RevealedFromDeck_IsNotInDeckNotTargetableAndStillLocatedInDeck()
    {
        // Scenario (per developer): an effect reveals a card from the deck and plays it.
        // Expected: while the play is attempted, the card is not counted in the deck, cannot be targeted,
        // and has not moved out of the Deck yet. The play then goes ahead and the card ends up on the field.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Deck);
        var observations = new List<Observation>();
        AddPlayedProbe(setup, cardId, Location.Deck, observations);

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, cardId)], Player0);

        Assert.Equal(1, played);
        AssertRevealed(observations, Location.Deck);
        AssertPlayedOntoField(setup, cardId);
    }

    [Fact]
    public async Task RevealedFromTrashForPlaying_IsStillFaceUpAndOtherTrashCardsStillCount()
    {
        // Scenario (per developer): the trash is a public zone, so every card in it is face-up. Face-up is still not the same as revealed:
        // a trash card can also be revealed for playing.
        // Setup: two cards in the trash, both face-up. One is played from the trash (revealed), the other is left alone.
        // Expected: the revealed card is excluded from the trash and cannot be targeted, even though it is face-up, and it stays face-up.
        // The other face-up trash card keeps counting as Trash and stays targetable, so the trash count drops by exactly one.
        var setup = Create();
        var playedId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Trash);
        var otherId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Trash);
        MakeFaceUp(setup, playedId);
        MakeFaceUp(setup, otherId);
        var trashBefore = setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0).Count();
        var revealed = new List<Observation>();
        var other = new List<Observation>();
        var revealedCardWasFaceUp = new List<bool>();
        AddPlayedProbe(setup, playedId, Location.Trash, revealed, () =>
        {
            other.Add(Observe(setup, otherId, Location.Trash));
            revealedCardWasFaceUp.Add(Get(setup, playedId).IsFaceup);
        });

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, playedId)], Player0);

        Assert.Equal(1, played);
        Assert.Equal(2, trashBefore);
        AssertRevealed(revealed, Location.Trash);
        Assert.All(revealed, observation => Assert.Equal(trashBefore - 1, observation.ZoneCount));
        Assert.All(revealedCardWasFaceUp, Assert.True); // Being revealed does not turn a face-up card face-down.
        Assert.NotEmpty(other);
        Assert.All(other, observation =>
        {
            Assert.True(observation.InZoneContents, "A face-up trash card that is not revealed still counts as Trash.");
            Assert.True(observation.Targetable, "A face-up trash card that is not revealed can still be targeted.");
        });
        AssertPlayedOntoField(setup, playedId);
    }

    [Fact]
    public async Task RevealedFromHandForPlaying_IsNotInHandNotTargetableAndStillLocatedInHand()
    {
        // Scenario (per developer): the player chooses to play a card from hand during the main phase.
        // Expected: while the play is attempted, the card is not counted in hand, cannot be targeted,
        // and has not moved out of the Hand yet. The play then goes ahead and the card ends up on the field.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var observations = new List<Observation>();
        AddPlayedProbe(setup, cardId, Location.Hand, observations);

        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PlayCardAction(cardId));
        BeginMainPhase(setup);

        await setup.PuzzleHandler.HandleAsync();

        AssertRevealed(observations, Location.Hand);
        AssertPlayedOntoField(setup, cardId);
    }

    [Fact]
    public async Task RevealedFromTrashForPlaying_IsNotInTrashNotTargetableAndStillLocatedInTrash()
    {
        // Scenario (per developer): an effect plays a card from the trash. It is not really revealed, but is treated the same.
        // Expected: while the play is attempted, the card is not counted in the trash, cannot be targeted,
        // and has not moved out of the Trash yet. The play then goes ahead and the card ends up on the field.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Trash);
        var observations = new List<Observation>();
        AddPlayedProbe(setup, cardId, Location.Trash, observations);

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, cardId)], Player0);

        Assert.Equal(1, played);
        AssertRevealed(observations, Location.Trash);
        AssertPlayedOntoField(setup, cardId);
    }

    [Fact]
    public async Task RevealedFromHandForDigivolve_IsNotInHandNotTargetableAndStillLocatedInHand()
    {
        // Scenario (per developer): the player digivolves a field Digimon with a card from hand.
        // Expected: while the digivolve is being performed (the [Digivolved] interrupt window), the card is not counted
        // in hand, cannot be targeted and is still located in Hand. Once the digivolve is done the card is the top card.
        var setup = Create();
        var (baseCardId, baseCharacterId) = CreateFieldCharacter(setup);
        var digivolutionCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var digivolveAbilityId = setup.CreateDigivolveAbility(digivolutionCardId, memoryCost: 1);
        var observations = new List<Observation>();
        AddProcedureProbe(setup, baseCardId, baseCharacterId, TriggerEvent.Digivolved, digivolutionCardId, observations);

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, digivolveAbilityId);

        await setup.PuzzleHandler.HandleAsync();

        AssertRevealed(observations, Location.Hand);
        var character = setup.GetRequiredService<IGameCharacterRepository>().Get(baseCharacterId)!;
        Assert.Equal(digivolutionCardId, character.TopCard);
        Assert.True(CardLocation(setup, digivolutionCardId).HasFlag(Location.BattleArea | Location.TopCard));
    }

    [Fact]
    public async Task CancelledDigivolve_UnrevealsTheCardAndLeavesItInHand()
    {
        // Requirement (per developer): the reveal lasts only while a procedure is in progress. If an interrupt cancels a digivolve,
        // the card stays in hand and is visible there again when the procedure ends.
        var setup = Create();
        var (baseCardId, baseCharacterId) = CreateFieldCharacter(setup);
        var digivolutionCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var memoryBefore = setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0);
        var digivolveAbilityId = setup.CreateDigivolveAbility(digivolutionCardId, memoryCost: 1);
        var observations = new List<Observation>();
        var interruptiveHandler = setup.GetRequiredService<IInterruptiveHandler>();
        AddProcedureProbe(
            setup,
            baseCardId,
            baseCharacterId,
            TriggerEvent.Digivolved,
            digivolutionCardId,
            observations,
            () => interruptiveHandler.CancelInterruptingEventForTarget(TriggerEvent.Digivolved, digivolutionCardId));

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, digivolveAbilityId);

        await setup.PuzzleHandler.HandleAsync();

        AssertRevealed(observations, Location.Hand);
        Assert.Contains(digivolutionCardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(Player0));
        Assert.False(CardLocation(setup, digivolutionCardId).HasFlag(Location.Revealed));
        Assert.Equal(memoryBefore, setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0));
        Assert.Equal(baseCardId, setup.GetRequiredService<IGameCharacterRepository>().Get(baseCharacterId)!.TopCard);
    }

    [Fact]
    public async Task RevealedFromHandForLink_IsNotInHandNotTargetableAndStillLocatedInHand()
    {
        // Scenario (per developer): the player links a card from hand to a field Digimon.
        // Expected: while the link is being performed (the [Linked] interrupt window), the card is not counted
        // in hand, cannot be targeted and is still located in Hand.
        var setup = Create();
        var (baseCardId, baseCharacterId) = CreateFieldCharacter(setup);
        var linkCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var linkAbilityId = setup.CreateLinkAbility(linkCardId, memoryCost: 0);
        var observations = new List<Observation>();
        AddProcedureProbe(setup, baseCardId, baseCharacterId, TriggerEvent.Linked, linkCardId, observations);

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, linkAbilityId);

        await setup.PuzzleHandler.HandleAsync();

        AssertRevealed(observations, Location.Hand);
    }

    [Fact]
    public async Task RevealedFromHandForUseOption_IsNotInHandNotTargetableAndStillLocatedInHand()
    {
        // Scenario (per developer): the player uses an Option card from hand.
        // Expected: while the use is being performed (the interrupt window of the procedure), the Option is not counted
        // in hand, cannot be targeted and is still located in Hand. Once the option is used it is in the trash.
        // Note: there is no dedicated "use option" trigger event yet, so the procedure is modelled with a Custom event.
        var setup = Create();
        var optionCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Option), Location.Hand);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        var useAbilityId = abilityService.CreateAbility(optionCardId);
        abilityService.SetAbilityType(useAbilityId, AbilityType.Procedure);
        abilityService.SetEvent(useAbilityId, TriggerEvent.Custom);
        abilityService.SetReasonModifier(useAbilityId, Reason.None);
        abilityService.SetLocation(useAbilityId, Location.Hand);
        abilityService.SetTargetLocation(useAbilityId, Location.Unknown, Location.Unknown);
        abilityService.SetCondition(useAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(useAbilityId, (_, _, _, _, _, _) => 1);
        abilityService.SetOperation(useAbilityId, (_, _, _, _, _, _, _) =>
            Task.FromResult(moveZoneService.TrashCards([Get(setup, optionCardId)])));
        abilityService.RegisterAbility(useAbilityId, optionCardId);

        var observations = new List<Observation>();
        var probeId = abilityService.CreateAbility(optionCardId);
        abilityService.SetAbilityType(probeId, AbilityType.Immediate);
        abilityService.SetEvent(probeId, TriggerEvent.Custom);
        abilityService.SetCondition(probeId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(probeId, (_, _, _, _, _, _, _) =>
        {
            observations.Add(Observe(setup, optionCardId, Location.Hand));
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(probeId, optionCardId);

        BeginMainPhase(setup);
        setup.ChooseProcedureActionOnce(_ => { }, useAbilityId);

        await setup.PuzzleHandler.HandleAsync();

        AssertRevealed(observations, Location.Hand);
        Assert.Contains(optionCardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Theory]
    [InlineData(Location.Hand)]
    [InlineData(Location.Trash)]
    public async Task RevealedForPlaying_DoesNotStopInterruptsFromTargetingExistingBattleAreaCharacters(Location origin)
    {
        // Scenario (per developer, ruling cases): while a card is being played, an interrupt can still interact with
        // another character that is already in the Battle Area, but not with the card being played.
        var setup = Create();
        var (fieldCardId, _) = CreateFieldCharacter(setup);
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), origin);
        var observations = new List<Observation>();
        var existingCharacterTargetable = new List<bool>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();
        AddPlayedProbe(setup, cardId, origin, observations, () =>
        {
            var targets = queryFieldService.GetMatchingCards(Player0, Location.BattleArea, Location.BattleArea).Select(card => card.GlobalId).ToList();
            existingCharacterTargetable.Add(targets.Contains(fieldCardId) && !targets.Contains(cardId));
        });

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, cardId)], Player0);

        Assert.Equal(1, played);
        AssertRevealed(observations, origin);
        Assert.NotEmpty(existingCharacterTargetable);
        Assert.All(existingCharacterTargetable, Assert.True);
    }

    [Fact]
    public async Task UseOption_RunsItsMainEffectWhileRevealedThenTrashesIt()
    {
        // Scenario (per developer): the Use Option procedure's operation does three things, in order:
        //   1. Checks the condition to use it (a Digimon of the Option's colour in the Battle Area or Breeding Area).
        //   2. Activates the Option's [Main] ability, which cannot be activated on its own, through the ability activation service.
        //   3. Trashes the Option card.
        // Expected: the Option is revealed (not in hand's contents, not targetable, still located in Hand) for the whole operation,
        // including while its [Main] effect runs. Afterwards it is in the trash, face-up (the trash default), and no longer revealed.
        // Trashing is modelled as part of the operation (not the procedure), so other Options (e.g. Delay) can put themselves elsewhere.
        var setup = Create();
        BeginMainPhase(setup);
        CreateFieldCharacter(setup);
        var optionCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Option), Location.Hand);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var abilityActivateService = setup.GetRequiredService<IAbilityActivateService>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();
        var steps = new List<string>();
        var duringMain = new List<Observation>();
        var duringOperationAfterMain = new List<Observation>();

        // The [Main] effect. It is only ever activated by the Use Option operation below.
        var mainAbilityId = abilityService.CreateAbility(optionCardId);
        abilityService.SetAbilityType(mainAbilityId, AbilityType.Manual);
        abilityService.SetLocation(mainAbilityId, Location.Hand);
        abilityService.SetActivation(mainAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(mainAbilityId, (_, _, _, _, _, _, _) =>
        {
            steps.Add("main");
            duringMain.Add(Observe(setup, optionCardId, Location.Hand));
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(mainAbilityId, optionCardId);

        var useAbilityId = abilityService.CreateAbility(optionCardId);
        abilityService.SetAbilityType(useAbilityId, AbilityType.Procedure);
        abilityService.SetEvent(useAbilityId, TriggerEvent.Custom);
        abilityService.SetReasonModifier(useAbilityId, Reason.None);
        abilityService.SetLocation(useAbilityId, Location.Hand);
        abilityService.SetTargetLocation(useAbilityId, Location.Unknown, Location.Unknown);
        abilityService.SetCondition(useAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(useAbilityId, (_, _, _, _, _, _) => 1);
        abilityService.SetOperation(useAbilityId, async (_, _, _, _, _, _, _) =>
        {
            // 1. Condition: a Digimon of the Option's colour is in the Battle Area or Breeding Area.
            var colour = Get(setup, optionCardId).CardData.Colour;
            var canUse = queryFieldService.IsExistingCards(
                Player0,
                Location.BattleArea | Location.BreedingArea,
                Location.Unknown,
                card => card.CardData.Colour == colour);
            steps.Add($"condition:{canUse}");
            if (!canUse)
            {
                return 0;
            }

            // 2. Activate the [Main] ability directly.
            var activated = await abilityActivateService.ActivateAbility(queryAbilityService.GetRegisteredAbilityById(mainAbilityId));
            steps.Add($"activated:{activated}");
            duringOperationAfterMain.Add(Observe(setup, optionCardId, Location.Hand));

            // 3. Trash the Option.
            var trashed = moveZoneService.TrashCards([Get(setup, optionCardId)]);
            steps.Add($"trashed:{trashed}");
            return trashed;
        });
        abilityService.RegisterAbility(useAbilityId, optionCardId);

        setup.ChooseProcedureActionOnce(_ => { }, useAbilityId);

        await setup.PuzzleHandler.HandleAsync();

        Assert.Equal(["condition:True", "main", "activated:True", "trashed:1"], steps);
        AssertRevealed(duringMain, Location.Hand);
        AssertRevealed(duringOperationAfterMain, Location.Hand);
        Assert.Equal(Location.Trash, CardLocation(setup, optionCardId));
        Assert.Contains(optionCardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
        Assert.DoesNotContain(optionCardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(Player0));
        Assert.True(Get(setup, optionCardId).IsFaceup, "A card in the trash is face-up.");
    }

    [Fact]
    public async Task CancelledPlayFromHand_ReturnsTheCardToHandWithoutToHandTriggerAndWithoutPayingMemory()
    {
        // Scenario (per developer, ruling cases): an interrupt cancels the play of a card from hand.
        // Expected: no successful play, no memory is paid, the card is back in hand, and no [To Hand] effect fires.
        var setup = Create();
        var memoryBefore = setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0);
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(playCost: 3), Location.Hand);
        var toHandAbilityId = AddToHandTrigger(setup, cardId);
        var observations = new List<Observation>();
        var interruptiveHandler = setup.GetRequiredService<IInterruptiveHandler>();
        AddPlayedProbe(setup, cardId, Location.Hand, observations, () => interruptiveHandler.CancelInterruptingEvent(TriggerEvent.Played));

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, cardId)], Player0);

        Assert.Equal(0, played);
        AssertRevealed(observations, Location.Hand);
        AssertReturnedToOriginalZone(setup, cardId, Location.Hand, memoryBefore);
        var (_, triggered) = setup.GetRequiredService<ITriggeredAbilityStackService>().GetTriggeredAbilitiesToActivate();
        Assert.DoesNotContain(toHandAbilityId, triggered.Select(ability => ability.AbilityIdentifier));
    }

    [Theory]
    [InlineData(Location.Deck)]
    [InlineData(Location.Trash)]
    public async Task CancelledPlayFromDeckOrTrash_ReturnsTheCardToItsOriginalZone(Location origin)
    {
        // Scenario (inferred from the developer's revealed-card lifetime: the state ends when the procedure ends):
        // an interrupt cancels the play of a card revealed from the deck or trash. It is unrevealed where it started,
        // it does not move to hand, and no memory is paid.
        var setup = Create();
        var memoryBefore = setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0);
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(playCost: 3), origin);
        var observations = new List<Observation>();
        var interruptiveHandler = setup.GetRequiredService<IInterruptiveHandler>();
        AddPlayedProbe(setup, cardId, origin, observations, () => interruptiveHandler.CancelInterruptingEvent(TriggerEvent.Played));

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, cardId)], Player0);

        Assert.Equal(0, played);
        AssertRevealed(observations, origin);
        AssertReturnedToOriginalZone(setup, cardId, origin, memoryBefore);
        Assert.DoesNotContain(cardId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(Player0));
    }

    [Theory]
    [InlineData(Location.Hand)]
    [InlineData(Location.Trash)]
    public async Task PlayThatBecomesUnaffordableAfterAnInterrupt_DoesNotProceedAndPaysNothing(Location origin)
    {
        // Scenario (per developer, ruling cases): the card is affordable when the play starts, but an interrupt lowers the memory gauge.
        // Expected: affordability is decided on the final gauge, so the play does not proceed, no memory is paid on top of the interrupt's
        // change, and the card is back in hand.
        // Memory rule used: a cost can be paid while (memory - cost) > -10.
        var setup = Create();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var memoryService = setup.GetRequiredService<IMemoryService>();
        memoryService.SetMemory(Player0, 3);
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(playCost: 5), origin);
        var observations = new List<Observation>();
        AddPlayedProbe(setup, cardId, origin, observations, () => memoryService.SetMemory(Player0, -6));

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([Get(setup, cardId)], Player0);

        Assert.Equal(0, played);
        AssertRevealed(observations, origin);
        AssertReturnedToOriginalZone(setup, cardId, origin, memoryBefore: -6);
        Assert.Equal(-6, gameStateRepository.GetMemory(Player0));
    }

    [Fact]
    public async Task SuccessfulPlayFromHand_ActivatesPlayedTriggersOnceTheCharacterIsEstablished()
    {
        // Scenario (per developer, ruling cases): a play that completes establishes the character in the Battle Area
        // and then its [On Play] effect triggers normally.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var onPlayId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(onPlayId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(onPlayId, AbilityTypeModifier.Character);
        abilityService.SetEvent(onPlayId, TriggerEvent.Played);
        abilityService.SetLocation(onPlayId, Location.BattleArea);
        abilityService.SetCondition(onPlayId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(onPlayId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityService.RegisterAbility(onPlayId, cardId);

        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PlayCardAction(cardId));
        BeginMainPhase(setup);

        await setup.PuzzleHandler.HandleAsync();

        AssertPlayedOntoField(setup, cardId);
        var (_, triggered) = setup.GetRequiredService<ITriggeredAbilityStackService>().GetTriggeredAbilitiesToActivate();
        Assert.Contains(onPlayId, triggered.Select(ability => ability.AbilityIdentifier));
    }

    /// <summary>What the rest of the engine sees of a card at one moment.</summary>
    private sealed record Observation(bool InZoneContents, bool Targetable, Location Location, int ZoneCount, bool InBattleArea);

    private static Observation Observe(PuzzleHandlerMockCreation setup, GameCardId cardId, Location zone)
    {
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();

        // The contents of the zone, for the player who owns the card.
        var owner = Player0;
        var contents = (zone == Location.Security
            ? queryFieldService.GetMatchingCards(Player0, Location.Unknown, Location.Security)
            : queryFieldService.GetMatchingCards(owner, zone, Location.Unknown))
            .Select(card => card.GlobalId);

        // Target selection searches the zone for both players, the same way a "choose 1 card in ..." effect does.
        var targetable = queryFieldService.GetMatchingCards(Player0, zone, zone).Any(card => card.GlobalId == cardId);
        var contentsList = contents.ToList();

        // A card that is only being played must not be a character in the Battle Area yet.
        var character = setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId);
        var inBattleArea = character is not null
            && fieldRepository.GetCharactersInBattleArea(Player0).Contains(character.CharacterIdentifier);
        return new Observation(contentsList.Contains(cardId), targetable, fieldRepository.GetCardLocation(cardId), contentsList.Count, inBattleArea);
    }

    private static void AssertRevealed(IReadOnlyCollection<Observation> observations, Location zone)
    {
        Assert.NotEmpty(observations); // The probe must have run while the card was revealed.
        Assert.All(observations, observation =>
        {
            Assert.False(observation.InZoneContents, $"A revealed card must not count as part of {zone}.");
            Assert.False(observation.Targetable, "A revealed card cannot be targeted.");
            Assert.True(observation.Location.HasFlag(zone), $"A revealed card has not moved yet, so it is still in {zone}, but it was in {observation.Location}.");
            Assert.False(observation.InBattleArea, "A card whose play or procedure is in progress is not in the Battle Area yet.");
        });
    }

    private static void AssertPlayedOntoField(PuzzleHandlerMockCreation setup, GameCardId cardId)
    {
        // The card was moved by the play, so it is no longer revealed: it is the top card of a character on the field.
        var character = setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId);
        Assert.NotNull(character);
        Assert.Contains(character.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
        Assert.True(CardLocation(setup, cardId).HasFlag(Location.BattleArea | Location.TopCard));
        Assert.False(CardLocation(setup, cardId).HasFlag(Location.Revealed));
    }

    private static void AssertReturnedToOriginalZone(PuzzleHandlerMockCreation setup, GameCardId cardId, Location origin, int memoryBefore)
    {
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var contents = origin switch
        {
            Location.Hand => fieldRepository.GetCardsInHand(Player0),
            Location.Deck => fieldRepository.GetCardsInDeck(Player0),
            Location.Trash => fieldRepository.GetCardsInTrash(Player0),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Only Hand, Deck and Trash can be returned to."),
        };
        Assert.Contains(cardId, contents);
        Assert.True(CardLocation(setup, cardId).HasFlag(origin));
        Assert.False(CardLocation(setup, cardId).HasFlag(Location.Revealed));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId));
        Assert.Equal(memoryBefore, setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0));
    }

    /// <summary>A Triggered [To Hand] ability on the card, so a test can tell whether the card was "returned to hand".</summary>
    private static AbilityId AddToHandTrigger(PuzzleHandlerMockCreation setup, GameCardId cardId)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.ToHand);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityService.RegisterAbility(abilityId, cardId);
        return abilityId;
    }

    /// <summary>
    /// Registers an Immediate [Played] ability on the played card. It runs in the first interrupt window of the play, which is the first point
    /// at which an ability can look at the game while the card is being played.
    /// </summary>
    private static void AddPlayedProbe(
        PuzzleHandlerMockCreation setup,
        GameCardId cardId,
        Location startingZone,
        List<Observation> observations,
        Action? during = null)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetLocation(abilityId, Location.Playing);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            observations.Add(Observe(setup, cardId, startingZone));
            during?.Invoke();
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, cardId);
    }

    /// <summary>
    /// Registers an Immediate ability for the procedure's event on the character the procedure targets. It runs in the interrupt window
    /// of the procedure, before the cost is paid and the procedure's operation runs, so the card from hand is still revealed.
    /// </summary>
    private static void AddProcedureProbe(
        PuzzleHandlerMockCreation setup,
        GameCardId targetTopCardId,
        GameCharacterId targetCharacterId,
        TriggerEvent procedureEvent,
        GameCardId revealedCardId,
        List<Observation> observations,
        Action? during = null)
    {
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilityRepository.CreateAbility(targetTopCardId);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityRepository.SetEvent(abilityId, procedureEvent);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            observations.Add(Observe(setup, revealedCardId, Location.Hand));
            during?.Invoke();
            return Task.FromResult(0);
        });
        abilityRepository.RegisterAbility(abilityId, targetCharacterId);
    }

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(Player0, 10);
        return setup;
    }

    private static void BeginMainPhase(PuzzleHandlerMockCreation setup)
    {
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
    }

    private static (GameCardId TopCardId, GameCharacterId CharacterId) CreateFieldCharacter(PuzzleHandlerMockCreation setup)
    {
        var topCardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.BattleArea | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(Player0, topCardId, Location.BattleArea);
        return (topCardId, characterId);
    }

    private static Card NewCard(CardTypes cardType = CardTypes.Digimon, int dp = 1000, short playCost = 1) => new()
    {
        SetId = "TEST-001",
        CardType = cardType,
        Colour = Colour.Red,
        CardName = 1,
        PlayCost = (short) (cardType == CardTypes.Option ? 0 : playCost),
        UseCost = (short) (cardType == CardTypes.Option ? 1 : 0),
        DP = dp,
    };

    /// <summary>
    /// Turns a card face-up through the card repository.
    /// </summary>
    private static void SetFaceUp(PuzzleHandlerMockCreation setup, GameCardId cardId, bool isFaceUp) =>
        setup.GetRequiredService<IGameCardRepository>().SetFaceUp(cardId, isFaceUp);

    private static void MakeFaceUp(PuzzleHandlerMockCreation setup, GameCardId cardId) => SetFaceUp(setup, cardId, true);

    private static GameCard Get(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;

    private static Location CardLocation(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(cardId);
}