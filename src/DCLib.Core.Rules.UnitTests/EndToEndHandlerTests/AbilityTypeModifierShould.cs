namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DerivedQueryServices.Cards;
using Mocking;
using Xunit;

public class AbilityTypeModifierShould
{
    [Fact]
    public void InheritedAbilityHandlerResolvesToCharacter()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var abilityContextService = setup.GetRequiredService<IQueryAbilityService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);

        // Create base character
        var baseCard = new Card
        {
            SetId = "BT1-200",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Yellow,
            CardName = 200,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var character = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create a digivolution card and add it as a top digivolution card to the character
        var digivolutionCard = new Card
        {
            SetId = "BT1-201",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Yellow,
            CardName = 201,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        // Simulate it being a digivolution card of the character
        var added = characterRepository.AddTopDigivolutionCard(character, digivolutionCardId);
        Assert.True(added, "Failed to add digivolution card to character");

        // Register an ability on the digivolution card that should resolve to the character via Inherited modifier
        var abilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        // Set modifier to Inherited
        abilityRepository.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Inherited);
        abilityService.RegisterAbility(abilityId, digivolutionCardId);

        // Act
        var registered = abilityRepository.GetRegisteredAbilityById(abilityId);
        var handler = abilityContextService.GetHandler(registered!);

        // Assert
        Assert.True(handler.IsCharacter, "Handler should be a character for inherited ability modifier");
        var handlerChar = handler.Match(
            c => throw new InvalidOperationException("Unexpected card handler"),
            ch => ch,
            p => throw new InvalidOperationException("Unexpected player handler"));

        Assert.Equal(character, handlerChar);
    }

    [Fact]
    public void LinkAbilityHandlerResolvesToCharacter()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        setup.GetRequiredService<IQueryCardService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var abilityContextService = setup.GetRequiredService<IQueryAbilityService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);

        // Create base character
        var baseCard = new Card
        {
            SetId = "BT1-300",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 300,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var character = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create a linked card and add it as a linked card to the character
        var linkedCard = new Card
        {
            SetId = "BT1-301",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 301,
            PlayCost = 1,
            Dp = 1000,
        };
        var linkedCardId = puzzleHandler.AddCardToLocation(player, linkedCard, Location.Hand);
        var added = characterRepository.AddLinkedCard(character, linkedCardId);
        Assert.True(added, "Failed to add linked card to character");

        // Register an ability on the linked card that should resolve to the character via Link modifier
        var abilityId = abilityService.CreateAbility(linkedCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        // Set modifier to Link
        abilityRepository.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Link);
        abilityService.RegisterAbility(abilityId, linkedCardId);

        // Act
        var registered = abilityRepository.GetRegisteredAbilityById(abilityId);
        var handler = abilityContextService.GetHandler(registered!);

        // Assert
        Assert.True(handler.IsCharacter, "Handler should be a character for link ability modifier");
        var handlerChar = handler.Match(
            c => throw new InvalidOperationException("Unexpected card handler"),
            ch => ch,
            p => throw new InvalidOperationException("Unexpected player handler"));

        Assert.Equal(character, handlerChar);
    }
}