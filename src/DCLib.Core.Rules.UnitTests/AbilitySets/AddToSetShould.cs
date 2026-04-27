namespace DCLib.Core.Rules.UnitTests.AbilitySets;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository.Models;
using Models;

public sealed class AddToSetShould
{
    private readonly GameCardId sourceCard = new();

    [Fact]
    public void AddToSet_AddsContinuousAbility()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Continuous);

        set.AddToSet(ability);

        Assert.Contains(ability, set.ContinuousAbilities);
    }

    [Fact]
    public void AddToSet_AddsActivatedAbility()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Activated);

        set.AddToSet(ability);

        Assert.Contains(ability, set.ActivatedAbilities);
    }

    [Fact]
    public void AddToSet_AddsTriggeredAbility()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered);

        set.AddToSet(ability);

        Assert.Contains(ability, set.TriggeredAbilities);
    }

    [Fact]
    public void AddToSet_AddsImmediateAbility()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Immediate);

        set.AddToSet(ability);

        Assert.Contains(ability, set.ImmediateAbilities);
    }

    [Fact]
    public void AddToSet_IgnoresUnknownAbility()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Unknown);

        set.AddToSet(ability);

        Assert.Empty(set.ContinuousAbilities);
        Assert.Empty(set.ActivatedAbilities);
        Assert.Empty(set.TriggeredAbilities);
        Assert.Empty(set.ImmediateAbilities);
    }

    [Fact]
    public void AddToSet_RegistersResetEvent()
    {
        var set = new AbilitySet();
        var ability = CreateAbility(AbilityType.Triggered, ResetEvent.TurnEnd);

        set.AddToSet(ability);

        Assert.Contains(ability, set.AbilitiesToReset[ResetEvent.TurnEnd]);
    }

    private RegisteredAbility CreateAbility(AbilityType type, ResetEvent resetEvent = 0)
    {
        return new()
        {
            AbilityIdentifier = Guid.NewGuid(),
            Source = sourceCard,
            OriginalSource = sourceCard,
            Event = TriggerEvent.Played,
            AbilityType = type,
            ResetInformation = new(resetEvent, 0),
        };
    }
}
