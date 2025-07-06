namespace DCLib.Core.UnitTests.AbilityService;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Game.Delegates;
using DCLib.Core.Services.AbilityService;

public class GetContinuousListShould
{
    private readonly AbilityService abilityService;

    private readonly GameCard sourceCard;

    public GetContinuousListShould()
    {
        abilityService = new AbilityService();
        var cardData = new Card
        {
            SetId = string.Empty,
            CardName = 0,
            CardType = CardTypes.Digimon,
            Colour = Colour.White,
            Cost = 5,
        };
        sourceCard = new GameCard(cardData, 0, abilityService)
        {
            CardLocation = Location.BattleArea,
        };
    }

    [Fact]
    public void AddAbility_ShouldAddToContinuousList_IfValid()
    {
        var ability = CreateTestAbility(AbilityType.Continuous);

        abilityService.AddAbility(ability);
        abilityService.UpdateContinuousAbilities();

        var actResult = abilityService.GetActivatedAbilities();
        Assert.DoesNotContain(ability, actResult);

        var contResult = abilityService.GetContinuousAbilities();
        Assert.Contains(ability, contResult);
    }

    private Ability CreateTestAbility(AbilityType abilityType)
    {
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            Source = sourceCard,
            Handler = sourceCard,
            AbilityType = abilityType,
            AbilityTypeModifier = AbilityTypeModifier.None,
            Location = sourceCard.CardLocation,
        };
        ability.SetCondition(DefaultFunctions.DefaultConditionFunction);
        return ability;
    }
}