namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Core.Repositories.AbilityRepository.Models;
using Game.Models;

public class CheckHandlerActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void ReturnsZero_WhenGroupNotRegistered()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameInstanceId(), 0);
        
        // Act
        var result = repository.CheckHandlerActivationCount(group);
        
        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void ReturnsCorrectCount_WhenGroupRegisteredMultipleTimes()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameInstanceId(), 0);
        repository.RegisterHandlerActivationCount(group);
        repository.RegisterHandlerActivationCount(group);
        
        // Act
        var result = repository.CheckHandlerActivationCount(group);

        // Assert
        Assert.Equal(2, result);
    }
}