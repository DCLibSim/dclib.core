namespace DCLib.Core.UnitTests.AbilitySets;

using Core.Repositories.AbilityRepository.Models;
using DCLib.Core.Data.Types;
using Game.Models;

public sealed class AbilitySetAddToSetShould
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
        var ability = CreateAbility(AbilityType.Triggered, TriggerEvent.Played);

        set.AddToSet(ability);

        Assert.Contains(ability, set.AbilitiesToReset[TriggerEvent.Played]);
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
