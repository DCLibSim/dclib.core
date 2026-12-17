namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using Data;
using Data.Types;
using Mocking;
using Rules.Repositories.AbilityRepository;
using Rules.Repositories.GameCharacterRepository;
using Rules.Repositories.GameFieldRepository;

public class MoveCardToHandShould
{
    [Theory]
    [InlineData(Location.DigivolutionCard)]
    [InlineData(Location.LinkedCard)]
    public async Task MoveOnlyTheGivenCardFromUnderACharacter(Location under)
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, under);

        var moved = await Move(scenario.Setup, card);

        var character = scenario.Setup.GetRequiredService<IGameCharacterRepository>().Get(scenario.CharacterId)!;
        Assert.Equal(1, moved);
        Assert.Contains(card, Field(scenario.Setup).GetCardsInHand(new Player(0)));
        Assert.Equal(scenario.CardId, character.TopCard);
        Assert.Empty(character.DigivolutionCards);
        Assert.Empty(character.LinkedCards);
    }

    [Theory]
    [InlineData(Location.Trash)]
    [InlineData(Location.Deck)]
    public async Task MoveACardFromAnotherZone(Location from)
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToLocation(new Player(0), Digimon(2), from);

        var moved = await Move(scenario.Setup, card);

        Assert.Equal(1, moved);
        Assert.Contains(card, Field(scenario.Setup).GetCardsInHand(new Player(0)));
    }

    [Fact]
    public async Task PromoteTheNextCardWhenTheTopCardIsMoved()
    {
        var scenario = NewScenario();
        var next = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);

        var moved = await Move(scenario.Setup, scenario.CardId);

        var character = scenario.Setup.GetRequiredService<IGameCharacterRepository>().Get(scenario.CharacterId)!;
        Assert.Equal(1, moved);
        Assert.Contains(scenario.CardId, Field(scenario.Setup).GetCardsInHand(new Player(0)));
        Assert.Equal(next, character.TopCard);
        Assert.False(Field(scenario.Setup).GetCharacterLocation(scenario.CharacterId).HasFlag(Location.Removed));
    }

    [Fact]
    public async Task NotMoveTheOnlyCardOfACharacter()
    {
        var scenario = NewScenario();

        var moved = await Move(scenario.Setup, scenario.CardId);

        Assert.Equal(0, moved);
        Assert.DoesNotContain(scenario.CardId, Field(scenario.Setup).GetCardsInHand(new Player(0)));
    }

    [Fact]
    public async Task RaiseToHandWithTheMovedCardAndNotFlagItAsDeleted()
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var heard = new List<(IReadOnlyList<GameCardId> Cards, Reason Reason)>();
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(card);
        abilities.SetAbilityType(abilityId, AbilityType.Triggered);
        abilities.SetEvent(abilityId, TriggerEvent.ToHand);
        abilities.SetLocation(abilityId, Location.AllZones);
        abilities.SetCondition(abilityId, (_, _, cards, _, _, _, reason, _) =>
        {
            heard.Add((cards.ToList(), reason));
            return true;
        });
        abilities.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.FromResult(0));
        abilities.RegisterAbility(abilityId, card);

        await Move(scenario.Setup, card);

        var toHand = Assert.Single(heard);
        Assert.Equal([card], toHand.Cards);
        Assert.Equal(Reason.Effect, toHand.Reason);
    }

    [Fact]
    public async Task LeaveTheCardWhereItIsWhenPrevented()
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(scenario.CardId);
        abilities.SetAbilityType(abilityId, AbilityType.Continuous);
        abilities.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilities.SetLocation(abilityId, Location.BattleArea);
        abilities.SetTargetLocation(abilityId, Location.AllZones, Location.Unknown);
        abilities.SetEffect(abilityId, AppliedEffect.CannotToHand);
        abilities.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilities.SetTarget(abilityId, (_, target, _, _, _) => target == card);
        abilities.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilities.RegisterAbility(abilityId, scenario.CharacterId);

        var moved = await Move(scenario.Setup, card);

        Assert.Equal(0, moved);
        Assert.DoesNotContain(card, Field(scenario.Setup).GetCardsInHand(new Player(0)));
    }

    private static Task<int> Move(PuzzleHandlerMockCreation setup, GameCardId card) =>
        setup.GetRequiredService<IGameStateService>().MoveCardsToHand([card], Reason.Effect);

    private static IGameFieldRepository Field(PuzzleHandlerMockCreation setup) => setup.GetRequiredService<IGameFieldRepository>();

    private static (PuzzleHandlerMockCreation Setup, GameCharacterId CharacterId, GameCardId CardId) NewScenario()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var (characterId, cardId) = setup.PuzzleHandler.AddCharacterOnField(new Player(0), Digimon(1), Location.BattleArea);
        return (setup, characterId, cardId);
    }

    private static Card Digimon(int name) => new()
    {
        SetId = $"SET-{name}", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = name, PlayCost = 1, Dp = 1000,
    };
}
