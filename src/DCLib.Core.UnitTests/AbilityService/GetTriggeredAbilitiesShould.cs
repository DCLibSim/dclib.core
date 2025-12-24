namespace DCLib.Core.UnitTests.AbilityService;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Game.Delegates;
using Repositories.AbilityRepository;
using Repositories.AbilityRepository.Models;

public class GetTriggeredListShould
{
    private readonly AbilityRepository abilityRepository;

    private readonly GameCard sourceCard;

    private readonly EventProperties defaultParameters;

    public GetTriggeredListShould()
    {
        abilityRepository = new AbilityRepository();

        var cardData = new Card
        {
            SetId = string.Empty,
            CardName = 0,
            CardType = CardTypes.Digimon,
            Colour = Colour.White,
            Cost = 5,
        };

        sourceCard = new GameCard(cardData, 0)
        {
            CardLocation = Location.BattleArea,
        };

        defaultParameters = new EventProperties
        {
            Targets = [sourceCard],
            TargetPlayer = sourceCard.Controller,
            ReasonAbility = null,
        };
    }

    [Fact]
    public void NotReturnAbility_IfConditionFails()
    {
        var ability = CreateTestAbility(TriggerEvent.Played, (a, b, c, d, e, f, g) => false);

        abilityRepository.AddAbility(ability);

        var result = abilityRepository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played, defaultParameters);

        Assert.Empty(result);
    }

    [Fact]
    public void NotReturnAbility_IfLocationDoesNotMatch()
    {
        var ability = CreateTestAbility(TriggerEvent.Played, null, Location.Hand);

        abilityRepository.AddAbility(ability);

        var result = abilityRepository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played, defaultParameters);

        Assert.Empty(result);
    }

    [Fact]
    public void NotReturnInheritedAbility_IfNotDigivolutionCard()
    {
        var ability = CreateTestAbility(TriggerEvent.Played, null, null, true);

        abilityRepository.AddAbility(ability);
        
        var result = abilityRepository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played, defaultParameters);

        Assert.Empty(result);
    }

    [Fact]
    public void ReturnInheritedAbility_IfDigivolutionCard()
    {
        sourceCard.CardLocation = Location.DigivolutionCard;
        var ability = CreateTestAbility(TriggerEvent.Played, null, null, true);

        abilityRepository.AddAbility(ability);

        var result = abilityRepository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played, defaultParameters);

        Assert.Contains(ability, result);
    }

    [Fact]
    public void ReturnAbility_IfConditionIsNull()
    {
        var ability = CreateTestAbility(TriggerEvent.Played);

        abilityRepository.AddAbility(ability);

        var result = abilityRepository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played, defaultParameters);

        Assert.Contains(ability, result);
    }

    [Fact]
    public void ReturnAbility_IfConditionReturnsTrue()
    {
        var ability = CreateTestAbility(TriggerEvent.Played, (a, b, c, d, e, f, g) => true);

        abilityRepository.AddAbility(ability);

        var result = abilityRepository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played, new EventProperties());

        Assert.Contains(ability, result);
    }

    private Ability CreateTestAbility(TriggerEvent triggerEvent, ConditionFunc? conditionFunc = null, Location? cardLocation = null, bool isInherited = false)
    {
        conditionFunc ??= DefaultFunctions.DefaultConditionFunction;

        var isInheritedModifier = isInherited ? AbilityTypeModifier.Inherited : AbilityTypeModifier.None;
        var isFieldModifier = AbilityTypeModifier.Field;
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            Source = sourceCard,
            Handler = sourceCard,
            AbilityType = AbilityType.Triggered,
            Event = triggerEvent,
            AbilityTypeModifier = isFieldModifier | isInheritedModifier,
            Location = cardLocation ?? sourceCard.CardLocation,
            HandlerPlayer = sourceCard.Controller,
            Condition = conditionFunc,
        };
        return ability;
    }
}
