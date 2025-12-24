namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Data.Types;
using Game.Models;

public sealed class GetTriggeredAbilitiesByEventTests
{
    [Fact]
    public void ReturnsAllTriggeredAbilitiesForEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Contains(ability, result);
    }
}