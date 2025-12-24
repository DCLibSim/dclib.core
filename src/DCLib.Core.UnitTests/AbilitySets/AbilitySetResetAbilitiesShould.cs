namespace DCLib.Core.UnitTests.AbilitySets;

using Core.Repositories.AbilityRepository.Models;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;

public sealed class AbilitySetResetAbilitiesShould
{
    private readonly GameCardId sourceCard = new();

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
        };
    }
}
