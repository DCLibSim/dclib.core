namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

public sealed class GetManualAbilitiesShould
{
    [Fact]
    public void ReturnsAllActivatedAbilities()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Activated,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        });

        // Act
        var result = repository.GetManualAbilities();

        // Assert
        Assert.Single(result, a => a.AbilityIdentifier == abilityId);
    }
}