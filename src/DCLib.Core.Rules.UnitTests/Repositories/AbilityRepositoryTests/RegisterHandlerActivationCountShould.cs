namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Rules.Repositories.AbilityRepository.Models;
using Rules.Repositories.EffectFlagRepository.Models;

public class RegisterHandlerActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void IncrementsCount_WhenCalled()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameCharacterId(), 0);
        
        // Act
        repository.RegisterHandlerActivationCount(group);

        // Assert
        Assert.Equal(1, repository.CheckHandlerActivationCount(group));
    }

    [Fact]
    public void RegistersResetEvent_AndResetsCount()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameCharacterId(), 0);
        
        // Act
        repository.RegisterHandlerActivationCount(group, new(ResetEvent.TurnEnd, 0));

        // Assert
        Assert.Equal(1, repository.CheckHandlerActivationCount(group));

        repository.ResetActivationCounts(ResetEvent.TurnEnd);
        Assert.Equal(0, repository.CheckHandlerActivationCount(group));
    }
}