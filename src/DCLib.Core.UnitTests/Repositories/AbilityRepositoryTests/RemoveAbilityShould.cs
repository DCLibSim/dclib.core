namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Data.Types;
using Game.Models;

public sealed class RemoveAbilityShould
{
    [Fact]
    public void RemovesAbilitySuccessfully()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Continuous,
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var removed = repository.RemoveAbility(ability.AbilityIdentifier);

        // Assert
        Assert.True(removed);
        Assert.DoesNotContain(ability, repository.GetContinuousAbilities());
    }

    [Fact]
    public void ReturnsFalseIfAbilityNotFound()
    {
        // Arrange
        var repository = new AbilityRepository();
        
        // Act
        var result = repository.RemoveAbility(Guid.NewGuid());
        
        // Assert
        Assert.False(result);
    }
}