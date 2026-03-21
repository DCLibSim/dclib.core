namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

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
            Source = new GameCardId(), OriginalSource = new GameCardId(),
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
    public void RemoveAbilityIgnoringCountdown()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Continuous,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            ResetInformation = new(ResetEvent.TurnEnd, 1),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.RemoveAbility(ability.AbilityIdentifier);

        // Assert
        Assert.True(result);
        Assert.Null(repository.GetAbilityById(ability.AbilityIdentifier));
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