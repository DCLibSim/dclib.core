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
/// Merging two characters (<c>MergeCharacters</c>, for example Blast DNA Digivolve) keeps the whole stack and links of the
/// character that leaves, unlike <c>PlaceCharacterAsDigivolutionCard</c>, which moves only its top card and trashes its
/// bottom cards. Each scenario plays through <see cref="PlayCardService"/> and invokes the tested move during an
/// Immediate [Played] ability.
/// </summary>
public class PlacingCharactersUnderCharactersShould
{
    private static readonly Player Player0 = new(0);

    // ---------------------------------------------------------------- the same lone card, two different intents

    [Fact]
    public async Task AllowPlacingACharacterWithOnlyATopCardUnderAnotherCharacter()
    {
        // Requirement: placing a whole character is not refused just because it only has one card.
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        var placedTopCard = placed.TopCard;
        var merged = false;
        GameCharacter? into = null;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), async (playing, moveZoneService) =>
        {
            into = playing;
            merged = await moveZoneService.MergeCharacters(playing, placed);
        });

        Assert.True(merged);
        Assert.NotNull(into);
        Assert.Single(setup.GetRequiredService<IGameCharacterRepository>().Get(into!.CharacterIdentifier)!.DigivolutionCards, placedTopCard);
        Assert.Null(setup.GetRequiredService<IGameCharacterRepository>().Get(placed.CharacterIdentifier));
    }

    [Fact]
    public async Task RefuseMovingTheOnlyCardOfACharacterUnderAnotherCharacter()
    {
        // Requirement: the same lone top card, moved as a single card, is refused and the old character is untouched.
        var setup = Create();
        var from = CreateFieldCharacter(setup, digivolutionCards: 0);
        var moved = true;
        GameCharacter? into = null;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (playing, moveZoneService) =>
        {
            into = playing;
            moved = moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, from.TopCard), playing);
            return Task.CompletedTask;
        });

        Assert.False(moved);
        Assert.NotNull(into);
        Assert.Empty(setup.GetRequiredService<IGameCharacterRepository>().Get(into!.CharacterIdentifier)!.DigivolutionCards);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(from.CharacterIdentifier));
    }

    // ---------------------------------------------------------------- placing a whole character

    [Fact]
    public async Task MoveTheWholeStackAndLinksWhenPlacingACharacter()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 2);
        var placedTop = placed.TopCard;
        var placedUnder = placed.DigivolutionCards.ToArray();
        var linkId = setup.PuzzleHandler.AddCardToCharacter(NewCard(), placed.CharacterIdentifier, Location.LinkedCard);
        var materialId = AddCard(setup, Location.Hand);
        var merged = false;
        GameCharacter? into = null;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), async (playing, moveZoneService) =>
        {
            into = playing;
            Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, materialId), playing));
            merged = await moveZoneService.MergeCharacters(playing, placed);
        });

        Assert.True(merged);
        // Requirement: the character's own cards stay first, then the placed character's top card, then its stack.
        Assert.NotNull(into);
        var mergedCharacter = setup.GetRequiredService<IGameCharacterRepository>().Get(into!.CharacterIdentifier)!;
        Assert.Equal(new[] { materialId }.Concat([placedTop]).Concat(placedUnder), mergedCharacter.DigivolutionCards);
        Assert.Contains(linkId, mergedCharacter.LinkedCards);
        Assert.DoesNotContain(placed.CharacterIdentifier, setup.GetRequiredService<IGameFieldRepository>().GetCharactersInBattleArea(Player0));
    }

    [Fact]
    public async Task LeaveTheTopCardOfTheCharacterItWasPlacedUnderOnTop()
    {
        var setup = Create();
        var placed = CreateFieldCharacter(setup, digivolutionCards: 0);
        GameCharacter? into = null;
        GameCardId? intoTop = null;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), async (playing, moveZoneService) =>
        {
            into = playing;
            intoTop = playing.TopCard;
            Assert.True(await moveZoneService.MergeCharacters(playing, placed));
        });

        Assert.NotNull(into);
        Assert.Equal(intoTop, setup.GetRequiredService<IGameCharacterRepository>().Get(into!.CharacterIdentifier)!.TopCard);
    }

    // ---------------------------------------------------------------- moving a single card out of a stack

    [Fact]
    public async Task LeaveTheNextCardOnTopWhenOnlyTheTopCardIsMovedOutOfAStack()
    {
        // Requirement: moving just the top card of a character with a stack is allowed, the old character stays on the
        // field, and its next card becomes the top card.
        var setup = Create();
        var from = CreateFieldCharacter(setup, digivolutionCards: 2);
        var movedTop = from.TopCard;
        var nextCard = from.DigivolutionCards[0];
        var lastCard = from.DigivolutionCards[1];
        var moved = false;
        GameCharacter? into = null;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (playing, moveZoneService) =>
        {
            into = playing;
            moved = moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, movedTop), playing);
            return Task.CompletedTask;
        });

        Assert.True(moved);
        Assert.NotNull(into);
        Assert.Single(setup.GetRequiredService<IGameCharacterRepository>().Get(into!.CharacterIdentifier)!.DigivolutionCards, movedTop);
        Assert.Equal(nextCard, from.TopCard);
        Assert.Equal(new[] { lastCard }, from.DigivolutionCards);
        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().Get(from.CharacterIdentifier));
    }

    [Fact]
    public async Task KeepTheRestOfTheStackWhenASingleDigivolutionCardIsMovedOut()
    {
        var setup = Create();
        var from = CreateFieldCharacter(setup, digivolutionCards: 2);
        var topCard = from.TopCard;
        var movedCard = from.DigivolutionCards[0];
        var keptCard = from.DigivolutionCards[1];
        GameCharacter? into = null;

        await PlayDuringInterrupt(setup, AddCard(setup, Location.Hand), (playing, moveZoneService) =>
        {
            into = playing;
            moveZoneService.AddCardToCharacterBottomDigivolutionCard(Get(setup, movedCard), playing);
            return Task.CompletedTask;
        });

        Assert.NotNull(into);
        Assert.Equal(topCard, from.TopCard);
        Assert.Equal(new[] { keptCard }, from.DigivolutionCards);
        Assert.Single(setup.GetRequiredService<IGameCharacterRepository>().Get(into!.CharacterIdentifier)!.DigivolutionCards, movedCard);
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
