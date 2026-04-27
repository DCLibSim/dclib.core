namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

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
            Handler = new GameCharacterId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetAbilityById(ability.AbilityIdentifier);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ability.AbilityIdentifier, result.AbilityIdentifier);
        Assert.Equal(ability.AbilityType, result.AbilityType);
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