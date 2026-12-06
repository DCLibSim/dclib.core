namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Services.AbilityService;
using AtomicActions.Memory;
using AtomicActions.Move;
using BaseQueryServices.Field;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.GameplayServices.Play;
using DCLib.Core.Rules.InterruptiveHandler;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using Mocking;
using Xunit;

/// <summary>
/// Developer requirement (rule 7-2-2-11 and the AncientTroymon / DigiXros example): while a card is being played, a
/// character for it exists in the Playing zone (<see cref="Location.Playing"/>).
/// <list type="bullet">
/// <item>While the play is being attempted, its card is not counted in its source zone, but remains located there.
/// If the play fails, it is restored without firing a [To Hand] trigger.</item>
/// <item>Cards placed under the Playing character really move at that moment, so everything that reacts to a card
/// leaving its zone can react.</item>
/// <item>If the play goes ahead, the character and everything in its stack move onto the field.</item>
/// <item>If the play cannot go ahead, the Playing character is removed, the card being played stays in hand, and every
/// card placed under the character is trashed.</item>
/// </list>
/// The play is driven by <see cref="PlayCardService"/>. An Immediate [Played] ability performs mid-play setup through
/// <see cref="MoveZoneService"/>.
/// </summary>
public class PlayingCharacterShould
{
    private static readonly Player Player0 = new(0);

    [Fact]
    public async Task ReturnTheCardToHandWithoutTriggeringToHandWhenThePlayFails()
    {
        var setup = Create();
        var cardId = AddCard(setup, Location.Hand);
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var wasVisibleInHandDuringPlay = true;
        var remainedLocatedInHandDuringPlay = false;

        var toHandAbilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(toHandAbilityId, AbilityType.Triggered);
        abilityService.SetEvent(toHandAbilityId, TriggerEvent.ToHand);
        abilityService.SetLocation(toHandAbilityId, Location.Hand);
        abilityService.SetCondition(toHandAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(toHandAbilityId, (_, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(toHandAbilityId, cardId);

        var played = await PlayDuringInterrupt(setup, cardId, (character, _) =>
        {
            wasVisibleInHandDuringPlay = queryFieldService
                .GetMatchingCards(Player0, Location.Hand, Location.Unknown)
                .Any(card => card.GlobalId == cardId);
            remainedLocatedInHandDuringPlay = CardLocation(setup, cardId).HasFlag(Location.Hand);
            Assert.True(fieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing));
            Assert.Equal(cardId, character.TopCard);
            return Task.CompletedTask;
        }, cancelPlay: true);

        Assert.Equal(0, played);
        Assert.False(wasVisibleInHandDuringPlay);
        Assert.True(remainedLocatedInHandDuringPlay);
        var (_, triggeredAbilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.DoesNotContain(toHandAbilityId, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
        Assert.Contains(cardId, queryFieldService.GetMatchingCards(Player0, Location.Hand, Location.Unknown)
            .Select(card => card.GlobalId));
    }

    [Fact]
    public async Task MoveCardsIntoThePlayingCharacterDuringThePlay()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var materialFromHand = AddCard(setup, Location.Hand);
        var field = CreateFieldCharacter(setup, digivolutionCards: 2);
        var movedTop = field.TopCard;
        var nextTop = field.DigivolutionCards[0];
        var lastMaterial = field.DigivolutionCards[1];
        var linkId = AddCard(setup, Location.Hand);
        var moveSucceeded = false;
        GameCharacter? playing = null;

        var played = await PlayDuringInterrupt(setup, playingCardId, (character, moveZoneService) =>
        {
            playing = character;
            var addedFromHand = moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromHand), character);
            var addedFromField = moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, movedTop), character);
            var linked = moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], character);
            moveSucceeded = addedFromHand && addedFromField && linked == 1;
            return Task.CompletedTask;
        }, cancelPlay: false); // The play goes ahead, so the cards stay. A cancelled play trashes them, see the test below.

        Assert.Equal(1, played);
        Assert.True(moveSucceeded);
        Assert.NotNull(playing);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var playedCharacter = characterRepository.Get(playing!.CharacterIdentifier)!;
        // Moving a card moves only that card: the field character keeps its remaining cards and its next card becomes its top card.
        Assert.Equal(new[] { materialFromHand, movedTop }, playedCharacter.DigivolutionCards);
        Assert.Single(playedCharacter.LinkedCards, linkId);
        var fieldCharacter = characterRepository.Get(field.CharacterIdentifier)!;
        Assert.Equal(nextTop, fieldCharacter.TopCard);
        Assert.Equal(new[] { lastMaterial }, fieldCharacter.DigivolutionCards);
        // The play went ahead, so everything moved onto the field with the played character.
        Assert.True(CardLocation(setup, materialFromHand).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, movedTop).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.BattleArea | Location.LinkedCard));
        var battleArea = setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0);
        Assert.Contains(field.CharacterIdentifier, battleArea);
        Assert.Contains(playedCharacter.CharacterIdentifier, battleArea);
    }

    [Fact]
    public async Task KeepTheWholeStackWhenThePlayGoesAhead()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var materialFromHand = AddCard(setup, Location.Hand);
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var materialFromField = field.DigivolutionCards[0];
        var linkId = AddCard(setup, Location.Hand);

        var played = await PlayDuringInterrupt(setup, playingCardId, (character, moveZoneService) =>
        {
            Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromHand), character));
            Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromField), character));
            Assert.Equal(1, moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], character));
            return Task.CompletedTask;
        }, cancelPlay: false);

        Assert.Equal(1, played);
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var character = characterRepository.GetCharacterFromCard(playingCardId);
        Assert.NotNull(character);
        Assert.Contains(character.CharacterIdentifier, fieldRepository.GetCharactersInBattleArea(Player0));
        Assert.False(fieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing));
        Assert.True(CardLocation(setup, playingCardId).HasFlag(Location.BattleArea | Location.TopCard));
        Assert.True(CardLocation(setup, materialFromHand).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, materialFromField).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.BattleArea | Location.LinkedCard));
        Assert.Equal(new[] { materialFromHand, materialFromField }, character.DigivolutionCards);
    }

    [Fact]
    public async Task TrashCardsPlacedUnderTheCharacterWhenAnInterruptCancelsThePlay()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var materialFromHand = AddCard(setup, Location.Hand);
        var field = CreateFieldCharacter(setup, digivolutionCards: 1);
        var materialFromField = field.DigivolutionCards[0];
        var linkId = AddCard(setup, Location.Hand);

        var played = await PlayDuringInterrupt(setup, playingCardId, (character, moveZoneService) =>
        {
            Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromHand), character));
            Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialFromField), character));
            Assert.Equal(1, moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], character));
            return Task.CompletedTask;
        }, cancelPlay: true);

        Assert.Equal(0, played);
        var trash = setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0).ToList();
        Assert.Contains(materialFromHand, trash);
        Assert.Contains(materialFromField, trash);
        Assert.Contains(linkId, trash);
        Assert.True(CardLocation(setup, playingCardId).HasFlag(Location.Hand));
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Null(characterRepository.GetCharacterFromCard(playingCardId));
        Assert.Null(characterRepository.GetCharacterFromCard(materialFromHand));
        Assert.Null(characterRepository.GetCharacterFromCard(materialFromField));
    }

    [Fact]
    public async Task DoNotMoveATokenOrTheOnlyCardOfAFieldCharacterIntoThePlayingCharacter()
    {
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var tokenId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(CardTypes.Token), Location.Hand);
        var field = CreateFieldCharacter(setup, digivolutionCards: 0);
        var onlyFieldCard = field.TopCard;
        var rejected = false;

        var played = await PlayDuringInterrupt(setup, playingCardId, (character, moveZoneService) =>
        {
            var tokenRejected = !moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, tokenId), character);
            var onlyCardRejected = !moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, onlyFieldCard), character);
            rejected = tokenRejected && onlyCardRejected && character.DigivolutionCards.Count == 0;
            return Task.CompletedTask;
        }, cancelPlay: true);

        Assert.Equal(0, played);
        Assert.True(rejected);
        Assert.True(CardLocation(setup, tokenId).HasFlag(Location.Hand));
        Assert.True(CardLocation(setup, onlyFieldCard).HasFlag(Location.BattleArea | Location.TopCard));
        Assert.Equal(onlyFieldCard, field.TopCard);
    }

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IMemoryService>().SetMemory(Player0, 10);
        return setup;
    }

    private static async Task<int> PlayDuringInterrupt(
        PuzzleHandlerMockCreation setup,
        GameCardId cardId,
        Func<GameCharacter, MoveZoneService, Task> duringPlay,
        bool cancelPlay)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var cardRepository = setup.GetRequiredService<IGameCardRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var interruptiveHandler = setup.GetRequiredService<IInterruptiveHandler>();
        var interruptRan = false;
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetLocation(abilityId, Location.Playing);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, async (_, _, _, targetCharacters, _, _, _) =>
        {
            var characterId = targetCharacters.Single();
            var character = characterRepository.Get(characterId)
                ?? throw new InvalidOperationException($"Playing character {characterId} was not found.");
            interruptRan = true;
            await duringPlay(character, moveZoneService);
            if (cancelPlay && !interruptiveHandler.CancelInterruptingEvent(TriggerEvent.Played))
            {
                throw new InvalidOperationException("The Played interrupt could not cancel the play.");
            }

            return 0;
        });
        abilityService.RegisterAbility(abilityId, cardId);

        var card = cardRepository.Get(cardId)
            ?? throw new InvalidOperationException($"Card {cardId} was not found.");
        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([card], Player0);

        Assert.True(interruptRan, "The Immediate [Played] ability should run during the card play.");
        return played;
    }

    private static Card NewCard(CardTypes cardType = CardTypes.Digimon) => new()
    {
        SetId = "TEST-001",
        CardType = cardType,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 3,
        Dp = 1000,
    };

    private static GameCardId AddCard(PuzzleHandlerMockCreation setup, Location location) =>
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), location);

    private static GameCard Get(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;

    private static Location CardLocation(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(cardId);

    /// <summary>A character on the battle area with the given number of digivolution cards under its top card.</summary>
    private static GameCharacter CreateFieldCharacter(PuzzleHandlerMockCreation setup, int digivolutionCards)
    {
        var topCardId = AddCard(setup, Location.BattleArea | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(Player0, topCardId, Location.BattleArea);
        for (var i = 0; i < digivolutionCards; i++)
        {
            setup.PuzzleHandler.AddCardToCharacter(NewCard(), characterId, Location.DigivolutionCard);
        }

        return setup.GetRequiredService<IGameCharacterRepository>().Get(characterId)!;
    }
}
