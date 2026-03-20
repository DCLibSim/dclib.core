namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using DCLib.Core.Game.Types;
using Game.Models;

public sealed class GetTriggeredAbilitiesByEventShould
{
    [Fact]
    public void ReturnsAllTriggeredAbilitiesForEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event =  TriggerEvent.Played,
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Contains(ability, result);
    }
    
    [Fact]
    public void DoesNotReturnTriggeredAbilityForOtherEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event =  TriggerEvent.Attack,
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.DoesNotContain(ability, result);
    }
}