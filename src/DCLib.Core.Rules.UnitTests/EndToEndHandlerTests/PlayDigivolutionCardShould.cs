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

public class PlayDigivolutionCardShould
{
    [Fact]
    public async Task PlayTheCardAsANewCharacterAndTakeItOutOfTheOldStack()
    {
        // ST2-15 Kaiser Nail plays a digivolution card from under a Digimon as another Digimon.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var (characterId, topCardId) = setup.PuzzleHandler.AddCharacterOnField(new Player(0), Digimon(1), Location.BattleArea);
        var card = setup.PuzzleHandler.AddCardToCharacter(Digimon(2), characterId, Location.DigivolutionCard);

        var played = await setup.GetRequiredService<IGameStateService>().PlayCards([card], new Player(0), overrideCost: 0);

        var characters = setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Equal(1, played);
        Assert.Equal(topCardId, characters.Get(characterId)!.TopCard);
        Assert.Empty(characters.Get(characterId)!.DigivolutionCards);
        var newCharacter = characters.GetCharacterFromCard(card)!;
        Assert.NotEqual(characterId, newCharacter.CharacterIdentifier);
        Assert.Equal(card, newCharacter.TopCard);
    }

    [Theory]
    [InlineData(Location.DigivolutionCard)]
    [InlineData(Location.LinkedCard)]
    public async Task LeaveTheCardUnderTheCharacterWhenThePlayFails(Location under)
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, under);

        var played = await Play(scenario.Setup, card, cost: 100);

        var characters = scenario.Setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Equal(0, played);
        Assert.Equal(scenario.CharacterId, characters.GetCharacterFromCard(card)!.CharacterIdentifier);
        Assert.Contains(card, characters.Get(scenario.CharacterId)!.AllCards);
    }

    [Fact]
    public async Task PlayACardOfADeletedCharacterFromTheTrash()
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        await scenario.Setup.GetRequiredService<IGameStateService>().DeleteCharacters([scenario.CharacterId], Reason.Effect);

        var played = await Play(scenario.Setup, card);

        var characters = scenario.Setup.GetRequiredService<IGameCharacterRepository>();
        Assert.Equal(1, played);
        Assert.Equal(card, characters.GetCharacterFromCard(card)!.TopCard);
        Assert.NotEqual(scenario.CharacterId, characters.GetCharacterFromCard(card)!.CharacterIdentifier);
        // The removed character keeps what it had, for abilities that look back at it.
        Assert.Equal([card], characters.Get(scenario.CharacterId)!.DigivolutionCards);
    }

    [Fact]
    public async Task NotPlayTheTopCardOfACharacterOnTheField()
    {
        var scenario = NewScenario();

        var played = await Play(scenario.Setup, scenario.CardId);

        Assert.Equal(0, played);
    }

    [Fact]
    public async Task OfferTheWhilePlayingAbilitiesOfACardPlayedFromUnderACharacter()
    {
        var scenario = NewScenario();
        var card = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var ran = false;
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(card);
        abilities.SetAbilityType(abilityId, AbilityType.Immediate);
        abilities.SetEvent(abilityId, TriggerEvent.Played);
        abilities.SetLocation(abilityId, Location.Playing);
        abilities.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilities.SetOperation(abilityId, (_, _, _, _, _, _, _, _) =>
        {
            ran = true;
            return Task.FromResult(0);
        });
        abilities.RegisterAbility(abilityId, card);

        await Play(scenario.Setup, card);

        Assert.True(ran);
    }

    private static Task<int> Play(PuzzleHandlerMockCreation setup, GameCardId card, int cost = 0) =>
        setup.GetRequiredService<IGameStateService>().PlayCards([card], new Player(0), overrideCost: cost);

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
