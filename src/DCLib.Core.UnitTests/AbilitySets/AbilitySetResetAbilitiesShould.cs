using System;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService.Models;

namespace DCLib.Core.UnitTests.AbilitySets;

public class ResetAbilitiesTests
{
    [Fact]
    public void ResetAbilities_ReturnsCorrectAbilities()
    {
        var set = new AbilitySet();
        var ability1 = CreateAbility(AbilityType.Immediate, TriggerEvent.OnAttack);
        var ability2 = CreateAbility(AbilityType.Continuous, TriggerEvent.OnAttack);

        set.AddToSet(ability1);
        set.AddToSet(ability2);

        var resetList = set.ResetAbilities(TriggerEvent.OnAttack).ToList();

        Assert.Contains(ability1, resetList);
        Assert.Contains(ability2, resetList);
    }

    [Fact]
    public void ResetAbility_RemovesFromCorrectList()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, TriggerEvent.OnDelete);

        set.AddToSet(ability);

        var removed = set.ResetAbility(ability);

        Assert.True(removed);
        Assert.DoesNotContain(ability, set.TriggeredAbilities);
        Assert.DoesNotContain(ability, set.AbilitiesToReset[TriggerEvent.OnDelete]);
    }

    [Fact]
    public void ResetAbility_ReturnsFalseIfNotPresent()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, TriggerEvent.OnDelete);

        var result = set.ResetAbility(ability);

        Assert.False(result);
    }

    private static Ability CreateAbility(AbilityType type, TriggerEvent resetEvent = 0)
    {
        var mock = new Mock<Ability>();
        mock.Setup(a => a.AbilityType).Returns(type);
        mock.Setup(a => a.ResetEvent).Returns(resetEvent);
        mock.Setup(a => a.GetResetEventsForAbility()).Returns(resetEvent != 0 ? new[] { resetEvent } : []);
        return mock.Object;
    }
}
