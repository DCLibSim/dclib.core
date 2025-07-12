namespace DCLib.Core.UnitTests.AbilityService;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Game.Delegates;
using DCLib.Core.Services.AbilityService;

public class GetActivatedListShould
{
    private readonly AbilityService abilityService;

    private readonly GameCard sourceCard;

    public GetActivatedListShould()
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
    public void GetActivatedListShould_NotReturnAbilityIfFailedCondition()
    {
        var ability = CreateTestAbility(AbilityType.Activated, (a, b, c, d, e, f, g) => false);

        abilityService.AddAbility(ability);

        var actResult = abilityService.GetActivatedAbilities();
        Assert.Empty(actResult);
    }

    [Fact]
    public void GetActivatedListShould_NotReturnAbilityIfLocationNotMatched()
    {
        var ability = CreateTestAbility(AbilityType.Activated, null, Location.Hand);

        abilityService.AddAbility(ability);

        var actResult = abilityService.GetActivatedAbilities();
        Assert.Empty(actResult);
    }

    [Fact]
    public void GetActivatedListShould_NotReturnInheritedAbility()
    {
        var ability = CreateTestAbility(AbilityType.Activated, null, null, true);

        abilityService.AddAbility(ability);

        var actResult = abilityService.GetActivatedAbilities();
        Assert.Empty(actResult);
    }

    [Fact]
    public void GetActivatedListShould_ReturnAbilityIfNoCondition()
    {
        var ability = CreateTestAbility(AbilityType.Activated);

        abilityService.AddAbility(ability);

        var actResult = abilityService.GetActivatedAbilities();
        Assert.Contains(ability, actResult);
    }

    [Fact]
    public void GetActivatedListShould_ReturnAbilityIfSuccessCondition()
    {
        var ability = CreateTestAbility(AbilityType.Activated, (a, b, c, d, e, f, g) => true);

        abilityService.AddAbility(ability);

        var actResult = abilityService.GetActivatedAbilities();
        Assert.Contains(ability, actResult);
    }

    [Fact]
    public void GetActivatedListShould_ReturnInheritedAbilityIfDigivolutionCard()
    {
        var ability = CreateTestAbility(AbilityType.Activated, null, null, true);

        sourceCard.CardLocation = Location.DigivolutionCard;

        abilityService.AddAbility(ability);

        var actResult = abilityService.GetActivatedAbilities();
        Assert.Contains(ability, actResult);
    }

    private Ability CreateTestAbility(AbilityType abilityType, ConditionFunc? conditionFunc = null, Location? cardLocation = null, bool isInherited = false)
    {
        conditionFunc ??= DefaultFunctions.DefaultConditionFunction;

        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            Source = sourceCard,
            Handler = sourceCard,
            AbilityType = abilityType,
            AbilityTypeModifier = isInherited ? AbilityTypeModifier.Inherited : AbilityTypeModifier.None,
            Location = cardLocation ?? sourceCard.CardLocation,
        };
        ability.SetCondition(conditionFunc);
        return ability;
    }
}
