namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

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