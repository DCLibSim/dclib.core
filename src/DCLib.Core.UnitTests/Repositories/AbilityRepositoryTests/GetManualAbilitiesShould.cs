namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using DCLib.Core.Game.Types;
using Game.Models;

public sealed class GetManualAbilitiesShould
{
    [Fact]
    public void ReturnsAllActivatedAbilities()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Activated,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetManualAbilities();

        // Assert
        Assert.Contains(ability, result);
    }
}