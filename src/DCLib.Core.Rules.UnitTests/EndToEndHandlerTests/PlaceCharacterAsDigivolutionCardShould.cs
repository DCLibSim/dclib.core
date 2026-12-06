namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using AtomicActions.Memory;
using AtomicActions.Move;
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

/// <summary>
/// Developer requirement: moving a <b>character</b> is different from moving a <b>card</b>.
/// <list type="bullet">
/// <item>Moving a card moves only that card, and does nothing if it is the only card of a character
/// (<c>AddCardToCharacterBottomDigivolutionCard</c>).</item>
/// <item>Moving a character moves its top card and trashes its bottom cards, and the character stops existing
/// (<c>PlaceCharacterAsDigivolutionCard</c>). For example the Paladin Mode ACE material of a DigiXros.</item>
/// </list>
/// This is not the same as <c>MergeCharacters</c>, which keeps the whole stack. Scenarios play a card through
/// <see cref="PlayCardService"/> and register an Immediate [Played] ability to perform the placement mid-play.
/// </summary>
public class PlaceCharacterAsDigivolutionCardShould
{
    private static readonly Player Player0 = new(0);

    [Fact]
    public async Task MoveTheTopCardUnderTheOtherCharacterAndTrashTheBottomCards()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 2);
        var placedTop = placed.TopCard;
        var placedBottom = placed.DigivolutionCards.ToArray();
        var result = false;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (into, moveZoneService) =>
        {
            result = moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        });

        Assert.True(result);
        Assert.Contains(placedTop, setup.GetRequiredService<IGameCharacterRepository>()
            .GetCharacterFromCard(placedTop)!.DigivolutionCards);
        // The play was not cancelled, so the played character has entered the battle area.
        Assert.True(CardLocation(setup, placedTop).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        var trash = setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0).ToList();
        Assert.All(placedBottom, card => Assert.Contains(card, trash));
    }

    [Fact]
    public async Task RemoveThePlacedCharacterFromTheField()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 1);

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (into, moveZoneService) =>
        {
            moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        });

        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
        Assert.DoesNotContain(placed.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
    }

    [Fact]
    public async Task AllowACharacterThatOnlyHasATopCard()
    {
        // This is the case a card move refuses: the only card of a character. Moving the character is allowed.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTop = placed.TopCard;
        var result = false;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (into, moveZoneService) =>
        {
            result = moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        });

        Assert.True(result);
        Assert.Contains(placedTop, setup.GetRequiredService<IGameCharacterRepository>()
            .GetCharacterFromCard(placedTop)!.DigivolutionCards);
        Assert.Empty(setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
    }

    [Fact]
    public async Task PlaceACharacterUnderACharacterThatIsAlreadyOnTheField()
    {
        var setup = Create();
        var into = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placed = CreateFieldCharacter(setup, digivolutionCards: 1);
        var placedTop = placed.TopCard;
        var placedBottom = placed.DigivolutionCards[0];
        var result = false;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (_, moveZoneService) =>
        {
            result = moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        });

        Assert.True(result);
        Assert.Single(setup.GetRequiredService<IGameCharacterRepository>()
            .Get(into.CharacterIdentifier)!.DigivolutionCards, placedTop);
        Assert.True(CardLocation(setup, placedTop).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.Contains(placedBottom, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact]
    public async Task PlaceAFieldCharacterUnderThePlayingCharacter()
    {
        // The played character is the recipient, and the existing field character is placed under it during the
        // [Played] interrupt. Its bottom cards are trashed.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 1);
        var placedCardId = placed.TopCard;
        var materialId = placed.DigivolutionCards[0];
        GameCharacter? into = null;
        var result = false;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (playing, moveZoneService) =>
        {
            into = playing;
            result = moveZoneService.PlaceCharacterAsDigivolutionCard(placed, playing);
            return Task.CompletedTask;
        });

        Assert.True(result);
        Assert.NotNull(into);
        Assert.Single(setup.GetRequiredService<IGameCharacterRepository>()
            .Get(into!.CharacterIdentifier)!.DigivolutionCards, placedCardId);
        // The play was not cancelled, so the played character has entered the battle area.
        Assert.True(CardLocation(setup, placedCardId).HasFlag(Location.BattleArea | Location.DigivolutionCard));
        Assert.Contains(materialId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
    }

    [Fact]
    public async Task TrashThePlacedTopCardToo_WhenThePlayThenFails()
    {
        // Rule 7-2-2-11: everything placed under the card being played is trashed when the play fails.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTop = placed.TopCard;
        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (into, moveZoneService) =>
        {
            moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        }, cancelPlay: true); // This scenario is about the play failing.

        Assert.Contains(placedTop, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact]
    public async Task RefuseToPlaceACharacterUnderItself()
    {
        var setup = Create();
        var top = AddCard(setup, Location.Hand);
        GameCharacter? character = null;
        var result = true;

        await PlayDuringInterrupt(setup, top, (playing, moveZoneService) =>
        {
            character = playing;
            result = moveZoneService.PlaceCharacterAsDigivolutionCard(playing, playing);
            return Task.CompletedTask;
        });

        Assert.False(result);
        Assert.NotNull(character);
        Assert.Equal(top, character!.TopCard);
        Assert.Empty(character.DigivolutionCards);
        Assert.Empty(setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    [Fact]
    public async Task TrashTheLinkedCardsOfThePlacedCharacter()
    {
        // Requirement: placing a character keeps only its top card. Its digivolution cards and its linked cards are trashed,
        // and none of them stays attached to anything.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 1);
        var placedTop = placed.TopCard;
        var materialId = placed.DigivolutionCards[0];
        var linkId = setup.PuzzleHandler.AddCardToCharacter(NewCard(), placed.CharacterIdentifier, Location.LinkedCard);
        var result = false;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (into, moveZoneService) =>
        {
            result = moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        });

        Assert.True(result);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var trash = setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0).ToList();
        Assert.Contains(linkId, trash);
        Assert.Contains(materialId, trash);
        Assert.DoesNotContain(placedTop, trash);
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.Trash));
        Assert.Null(characterRepository.GetCharacterFromCard(linkId));
        Assert.Null(characterRepository.GetCharacterFromCard(materialId));
        Assert.Null(characterRepository.Get(placed.CharacterIdentifier));
        Assert.NotNull(characterRepository.GetCharacterFromCard(placedTop));
    }

    [Fact]
    public async Task TrashTheLinkedCardsOfThePlacedCharacter_WhenThePlayThenFails()
    {
        // Requirement: the placed character's linked cards are trashed when it is placed, and the play failing afterwards does not
        // bring them back. Its top card is trashed too, as it was placed under the card being played.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTop = placed.TopCard;
        var linkId = setup.PuzzleHandler.AddCardToCharacter(NewCard(), placed.CharacterIdentifier, Location.LinkedCard);
        var playingCardId = AddCard(setup, Location.Hand);

        await PlayDuringInterrupt(setup, playingCardId, (into, moveZoneService) =>
        {
            moveZoneService.PlaceCharacterAsDigivolutionCard(placed, into);
            return Task.CompletedTask;
        }, cancelPlay: true);

        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var trash = fieldRepository.GetCardsInTrash(Player0).ToList();
        Assert.Contains(linkId, trash);
        Assert.Contains(placedTop, trash);
        Assert.Contains(playingCardId, fieldRepository.GetCardsInHand(Player0));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(linkId));
    }

    [Fact]
    public async Task TrashCardsLinkedToThePlayingCharacter_WhenThePlayIsCancelled()
    {
        // Requirement: a card linked to the playing character during the play is trashed when the play is cancelled,
        // the same as any other card placed under it. The card being played returns to hand.
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var linkId = AddCard(setup, Location.Hand);
        var linked = 0;

        var played = await PlayDuringInterrupt(setup, playingCardId, (playing, moveZoneService) =>
        {
            linked = moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], playing);
            return Task.CompletedTask;
        }, cancelPlay: true);

        Assert.Equal(0, played);
        Assert.Equal(1, linked);
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(linkId, fieldRepository.GetCardsInTrash(Player0));
        Assert.DoesNotContain(linkId, fieldRepository.GetCardsInHand(Player0));
        Assert.Contains(playingCardId, fieldRepository.GetCardsInHand(Player0));
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(linkId));
    }

    [Fact]
    public async Task KeepCardsLinkedToThePlayingCharacter_WhenThePlayGoesAhead()
    {
        // Requirement: the same link, when the play is not cancelled, stays linked to the character that enters the battle area.
        var setup = Create();
        var playingCardId = AddCard(setup, Location.Hand);
        var linkId = AddCard(setup, Location.Hand);

        var played = await PlayDuringInterrupt(setup, playingCardId, (playing, moveZoneService) =>
        {
            Assert.Equal(1, moveZoneService.LinkCardsToCharacter([Get(setup, linkId)], playing));
            return Task.CompletedTask;
        });

        Assert.Equal(1, played);
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Contains(linkId, characterRepository.GetCharacterFromCard(playingCardId)!.LinkedCards);
        Assert.True(CardLocation(setup, linkId).HasFlag(Location.BattleArea | Location.LinkedCard));
        Assert.DoesNotContain(linkId, setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(Player0));
    }

    // ---------------------------------------------------------------- helpers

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
        bool cancelPlay = false)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var interruptiveHandler = setup.GetRequiredService<IInterruptiveHandler>();
        var interruptRan = false;
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetLocation(abilityId, Location.Playing);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, async (_, _, _, targets, _, _, _) =>
        {
            var character = characterRepository.Get(targets.Single())
                ?? throw new InvalidOperationException("The playing character was not found.");
            interruptRan = true;
            await duringPlay(character, setup.GetRequiredService<MoveZoneService>());
            if (cancelPlay && !interruptiveHandler.CancelInterruptingEvent(TriggerEvent.Played))
            {
                throw new InvalidOperationException("The Played interrupt could not cancel the play.");
            }

            return 0;
        });
        abilityService.RegisterAbility(abilityId, cardId);
        var card = setup.GetRequiredService<IGameCardRepository>().Get(cardId)
            ?? throw new InvalidOperationException($"Card {cardId} was not found.");
        var result = await setup.GetRequiredService<PlayCardService>().PlayCards([card], Player0);
        Assert.True(interruptRan, "The Immediate [Played] ability should run during the card play.");
        return result;
    }

    private static Card NewCard() => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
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
