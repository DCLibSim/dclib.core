namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Data.Types;
using Game.Models;

public sealed class GetImmediateAbilitiesByEventTests
{
    [Fact]
    public void ReturnsAllImmediateAbilitiesForEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Immediate,
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Contains(ability, result);
    }
}