namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using DCLib.Core.Game.Types;
using Game.Models;

public sealed class GetAbilityByIdShould
{
    [Fact]
    public void ReturnsAbilityIfExists()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Continuous,
            Source = new GameCardId(),
            OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetAbilityById(ability.AbilityIdentifier);

        // Assert
        Assert.Equal(ability, result);
    }

    [Fact]
    public void ReturnsNullIfNotFound()
    {
        // Arrange
        var repository = new AbilityRepository();
        
        // Act
        var result = repository.GetAbilityById(Guid.NewGuid());
        
        // Assert
        Assert.Null(result);
    }
}