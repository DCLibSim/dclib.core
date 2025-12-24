namespace DCLib.Core.UnitTests.AbilitySets;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Game.Models;
using Repositories.AbilityRepository.Models;

public class AbilitySetResetAbilitiesShould
{
    private readonly GameCard sourceCard;

    public AbilitySetResetAbilitiesShould()
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardName = 0,
            CardType = CardTypes.Digimon,
            Colour = Colour.White,
            Cost = 5,
        };
        sourceCard = new GameCard(cardData, 0);
    }

    [Fact]
    public void ResetAbilities_ReturnsCorrectAbilities()
    {
        var set = new AbilitySet();
        var ability1 = CreateAbility(AbilityType.Immediate, TriggerEvent.Attack);
        var ability2 = CreateAbility(AbilityType.Continuous, TriggerEvent.Attack);

        set.AddToSet(ability1);
        set.AddToSet(ability2);

        var resetList = set.ResetAbilities(TriggerEvent.Attack).ToList();

        Assert.Contains(ability1, resetList);
        Assert.Contains(ability2, resetList);
    }

    [Fact]
    public void ResetAbility_RemovesFromCorrectList()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, TriggerEvent.Deleted);

        set.AddToSet(ability);

        var removed = set.ResetAbility(ability);

        Assert.True(removed);
        Assert.DoesNotContain(ability, set.TriggeredAbilities);
        Assert.DoesNotContain(ability, set.AbilitiesToReset[TriggerEvent.Deleted]);
    }

    [Fact]
    public void ResetAbility_ReturnsFalseIfNotPresent()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, TriggerEvent.Deleted);

        var result = set.ResetAbility(ability);

        Assert.False(result);
    }

    private Ability CreateAbility(AbilityType type, TriggerEvent resetEvent = 0)
    {
        return new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            Source = sourceCard,
            Event = TriggerEvent.Played,
            AbilityType = type,
            ResetEvent = resetEvent,
            HandlerPlayer = sourceCard.Controller,
        };
    }
}
