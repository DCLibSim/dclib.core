namespace DCLib.Core.Rules.UnitTests.AbilitySets;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository.Models;
using Models;

public sealed class ResetAbilitiesShould
{
    private readonly GameCardId sourceCard = new();

    [Fact]
    public void ResetAbilities_ReturnsCorrectAbilities()
    {
        var set = new AbilitySet();
        var ability1 = CreateAbility(AbilityType.Immediate, ResetEvent.TurnEnd);
        var ability2 = CreateAbility(AbilityType.Continuous, ResetEvent.TurnEnd);

        set.AddToSet(ability1);
        set.AddToSet(ability2);

        var resetList = set.ResetAbilities(ResetEvent.TurnEnd).ToList();

        Assert.Contains(ability1, resetList);
        Assert.Contains(ability2, resetList);
    }

    [Fact]
    public void ResetAbility_RemovesFromCorrectList()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, ResetEvent.TurnEnd);

        set.AddToSet(ability);

        var removed = set.ResetAbility(ability);

        Assert.True(removed);
        Assert.DoesNotContain(ability, set.TriggeredAbilities);
        Assert.DoesNotContain(ability, set.AbilitiesToReset[ResetEvent.TurnEnd]);
    }

    [Fact]
    public void ResetAbility_ReturnsFalseIfNotPresent()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, ResetEvent.TurnEnd);

        var result = set.ResetAbility(ability);

        Assert.False(result);
    }

    private RegisteredAbility CreateAbility(AbilityType type, ResetEvent resetEvent = 0)
    {
        return new RegisteredAbility
        {
            AbilityIdentifier = Guid.NewGuid(),
            Source = sourceCard,
            OriginalSource = sourceCard,
            Event = TriggerEvent.Played,
            AbilityType = type,
            ResetInformation = new(resetEvent,0),
        };
    }
}
