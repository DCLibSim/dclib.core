namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using DCLib.Core.Game.Types;
using Game.Models;

public sealed class GetContinuousAbilitiesShould
{
    [Fact]
    public void ReturnsAllContinuousAbilities()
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
        var result = repository.GetContinuousAbilities();

        // Assert
        Assert.Contains(ability, result);
    }
}