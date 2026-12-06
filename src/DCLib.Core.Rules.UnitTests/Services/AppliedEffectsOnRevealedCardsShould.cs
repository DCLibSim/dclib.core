namespace DCLib.Core.Rules.UnitTests.Services;

using AbilityStateServices.AppliedEffect;
using Abstractions.Services.AbilityService;
using Abstractions.Types;
using BaseQueryServices.Field;
using Data;
using Data.Types;
using Rules.Repositories.GameFieldRepository;
using UnitTests.EndToEndHandlerTests.Mocking;
using Xunit;

public sealed class AppliedEffectsOnRevealedCardsShould
{
    [Fact]
    public void ApplyAFieldEffectToARevealedCardWithoutMakingItNormallyTargetable()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);

        var sourceCardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        var sourceCharacterId = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCardId, Location.BattleArea);
        var targetCardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        }, Location.Hand);

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(sourceCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetTargetLocation(abilityId, Location.Hand, Location.Unknown);
        abilityService.SetEffect(abilityId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (_, card, _, _, _) => card == targetCardId);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId, sourceCharacterId);

        Assert.True(setup.GetRequiredService<IGameFieldRepository>().RevealCard(targetCardId));

        var appliedEffects = setup.GetRequiredService<IAppliedEffectService>();
        var queryFieldService = setup.GetRequiredService<IQueryFieldService>();

        Assert.Contains(abilityId, appliedEffects
            .GetAppliedEffectsForCard(targetCardId, AppliedEffect.CannotDigivolve)
            .Select(ability => ability.AbilityIdentifier));
        Assert.DoesNotContain(targetCardId, queryFieldService
            .GetMatchingCards(player, Location.Hand, Location.Unknown)
            .Select(card => card.GlobalId));
    }
}
