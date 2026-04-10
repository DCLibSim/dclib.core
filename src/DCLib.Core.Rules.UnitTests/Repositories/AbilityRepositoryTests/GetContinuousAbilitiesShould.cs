namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

public sealed class GetContinuousAbilitiesShould
{
    [Fact]
    public void ReturnsAllContinuousAbilities()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Continuous,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        });

        // Act
        var result = repository.GetContinuousAbilities();

        // Assert
        Assert.Single(result, a => a.AbilityIdentifier == abilityId);
    }
}