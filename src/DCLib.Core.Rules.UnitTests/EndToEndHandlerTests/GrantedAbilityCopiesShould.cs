namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using Mocking;
using Xunit;

/// <summary>
/// Scenarios modelled on ST1-11 WarGreymon: "[Your Turn] For every 2 digivolution cards this Digimon has, it gains
/// &lt;Security Attack +1&gt;." The granting ability's value is the number of copies of the Security Attack ability.
/// </summary>
public class GrantedAbilityCopiesShould
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(6, 3)]
    public void GrantOneCopyForEveryTwoDigivolutionCards(int digivolutionCards, int expectedCopies)
    {
        var scenario = new WarGreymonScenario();

        for (var i = 0; i < digivolutionCards; i++)
        {
            scenario.AddDigivolutionCard();
        }

        // A Digimon checks 1 security by default, plus 1 for each granted copy.
        Assert.Equal(1 + expectedCopies, scenario.SecurityAttack());
        Assert.Equal(expectedCopies, scenario.GrantedCopies().Count);
    }

    [Fact]
    public async Task UpdateSecurityAttackAsTheValueChanges()
    {
        var scenario = new WarGreymonScenario();
        var digivolutionCards = new List<GameCardId>();
        Assert.Equal(1, scenario.SecurityAttack());

        // Security Attack follows the value upwards, one digivolution card at a time.
        foreach (var expected in new[] { 1, 2, 2, 3 })
        {
            digivolutionCards.Add(scenario.AddDigivolutionCard());
            Assert.Equal(expected, scenario.SecurityAttack());
        }

        var originalCopies = scenario.GrantedCopies();

        // And back down again, as digivolution cards leave the stack.
        foreach (var (card, expected) in digivolutionCards.Zip(new[] { 2, 2, 1, 1 }))
        {
            await scenario.ReturnToHand(card);
            Assert.Equal(expected, scenario.SecurityAttack());
        }

        Assert.Empty(scenario.GrantedCopies());

        // Rising again brings back the same copies, rather than creating new ones.
        for (var i = 0; i < 4; i++)
        {
            scenario.AddDigivolutionCard();
        }

        Assert.Equal(3, scenario.SecurityAttack());
        Assert.Equal(originalCopies, scenario.GrantedCopies());
    }

    private sealed class WarGreymonScenario
    {
        private readonly PuzzleHandlerMockCreation setup = PuzzleHandlerMockCreation.Create();
        private readonly GameCharacterId characterId;
        private int nextCardName = 100;

        public WarGreymonScenario()
        {
            var abilityService = setup.GetRequiredService<IAbilityService>();
            var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
            var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
            var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();

            setup.PuzzleHandler.InitializeDuelPuzzle();
            var player = new Player(0);

            (characterId, var warGreymonCardId) = setup.PuzzleHandler.AddCharacterOnField(
                player,
                new Card { SetId = "ST1-11", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 12, Dp = 12000 },
                Location.BattleArea);

            // The label ability: <Security Attack +1>. It is left unregistered, so it only applies through the grant.
            var securityAttackId = abilityService.CreateAbility(warGreymonCardId);
            abilityService.SetAbilityType(securityAttackId, AbilityType.Continuous);
            abilityService.SetLocation(securityAttackId, Location.BattleArea);
            abilityService.SetEffect(securityAttackId, AppliedEffect.UpdateSecurityAttack);
            abilityService.SetCondition(securityAttackId, (_, _, _, _, _, _, _) => true);
            abilityService.SetValue(securityAttackId, (_, _, _, _, _, _) => 1);

            // WarGreymon grants to itself, so the ability does not have the Field modifier.
            var grantId = abilityService.CreateAbility(warGreymonCardId);
            abilityService.SetAbilityType(grantId, AbilityType.Continuous);
            abilityService.SetAbilityTypeModifier(grantId, AbilityTypeModifier.Character);
            abilityService.SetLocation(grantId, Location.BattleArea);
            abilityService.SetEffect(grantId, AppliedEffect.GrantAbilities);
            abilityService.SetCondition(grantId, (_, _, _, _, _, _, _) => gameStateRepository.GetTurnPlayer() == player);
            abilityService.SetValue(grantId, (_, _, _, _, _, _) =>
                queryCharacterService.GetCharacter(characterId).DigivolutionCards.Count() / 2);
            abilityRepository.SetLabelObject(grantId, securityAttackId.ToGuid());
            abilityService.RegisterAbility(grantId, warGreymonCardId);
        }

        public GameCardId AddDigivolutionCard()
        {
            var cardName = nextCardName++;
            return setup.PuzzleHandler.AddCardToCharacter(
                new Card { SetId = $"TEST-{cardName}", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = cardName, PlayCost = 1, Dp = 1000 },
                characterId,
                Location.DigivolutionCard);
        }

        public async Task ReturnToHand(GameCardId cardId)
        {
            var card = setup.GetRequiredService<IQueryCardService>().GetCardById(cardId);
            await setup.GetRequiredService<MoveZoneService>().AddToHand([card], Reason.Effect);
        }

        public int? SecurityAttack()
        {
            var queryCharacterService = setup.GetRequiredService<IQueryCharacterService>();
            return queryCharacterService.GetSecurityAttack(queryCharacterService.GetCharacter(characterId));
        }

        public HashSet<AbilityId> GrantedCopies() =>
            setup.GetRequiredService<IQueryAbilityService>()
                .GetAbilitiesRegisteredToHandler(characterId, AbilityType.Continuous)
                .Where(ability => ability.Effect == AppliedEffect.UpdateSecurityAttack)
                .Select(ability => ability.AbilityIdentifier)
                .ToHashSet();
    }
}