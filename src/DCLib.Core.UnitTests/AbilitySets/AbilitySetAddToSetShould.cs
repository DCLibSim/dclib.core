namespace DCLib.Core.UnitTests.AbilitySets;

using DCLib.Core.Services.AbilityService.Models;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.UnitTests.DefaultService;
using DCLib.Core.Data;

public class AbilitySetAddToSetShould
{
    private readonly GameCard sourceCard;

    public AbilitySetAddToSetShould()
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardName = 0,
            CardType = CardTypes.Digimon,
            Colour = Colour.White,
            Cost = 5,
        };
        sourceCard = new GameCard(cardData, 0, new DefaultAbilityService());
    }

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
