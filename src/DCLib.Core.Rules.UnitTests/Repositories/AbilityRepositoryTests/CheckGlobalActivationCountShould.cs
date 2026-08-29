namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using DCLib.Core.Rules.Repositories.AbilityRepository;
using Rules.Repositories.AbilityRepository.Models;
using Rules.Repositories.EffectFlagRepository.Models;

public class CheckGlobalActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void ReturnsZero_WhenGroupNotRegistered()
    {
        // Arrange
        var group = new GlobalEffectGroup("T-001", 0);
        
        // Act
        var result = repository.CheckGlobalActivationCount(group);
        
        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void ReturnsCorrectCount_WhenGroupRegisteredMultipleTimes()
    {
        // Arrange
        var group = new GlobalEffectGroup("T-001", 0);
        repository.RegisterGlobalActivationCount(group);
        repository.RegisterGlobalActivationCount(group);
        
        // Act
        var result = repository.CheckGlobalActivationCount(group);

        // Assert
        Assert.Equal(2, result);
    }
}