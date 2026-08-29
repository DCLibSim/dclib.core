namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Rules.Repositories.AbilityRepository.Models;
using Rules.Repositories.EffectFlagRepository.Models;

public class CheckHandlerActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void ReturnsZero_WhenGroupNotRegistered()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameCharacterId(), 0);
        
        // Act
        var result = repository.CheckHandlerActivationCount(group);
        
        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void ReturnsCorrectCount_WhenGroupRegisteredMultipleTimes()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameCharacterId(), 0);
        repository.RegisterHandlerActivationCount(group);
        repository.RegisterHandlerActivationCount(group);
        
        // Act
        var result = repository.CheckHandlerActivationCount(group);

        // Assert
        Assert.Equal(2, result);
    }
}