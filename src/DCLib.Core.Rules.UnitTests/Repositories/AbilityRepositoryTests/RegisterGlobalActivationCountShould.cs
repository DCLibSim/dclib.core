namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Rules.Repositories.AbilityRepository.Models;
using Rules.Repositories.EffectFlagRepository.Models;

public class RegisterGlobalActivationCountShould
{[Fact]
    public void IncrementsGlobalCount_WhenCalled()
    {
        // Arrange
        var group = new GlobalEffectGroup("T-001", 0);
        var repository = new AbilityRepository();
        
        // Act
        repository.RegisterGlobalActivationCount(group);

        // Assert
        Assert.Equal(1, repository.CheckGlobalActivationCount(group)); // returns true since count > 0
    }

    [Fact]
    public void RegistersResetEvent_AndResetsCount()
    {
        // Arrange
        var group = new GlobalEffectGroup("T-001", 0);
        var repository = new AbilityRepository();
        
        // Act
        repository.RegisterGlobalActivationCount(group, new(ResetEvent.TurnEnd, 0));

        // Assert
        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        Assert.True(result);
    }
}