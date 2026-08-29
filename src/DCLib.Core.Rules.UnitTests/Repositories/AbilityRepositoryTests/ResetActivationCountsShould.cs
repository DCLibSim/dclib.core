namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Rules.Repositories.AbilityRepository.Models;
using Rules.Repositories.EffectFlagRepository.Models;

public class ResetActivationCountsShould
{[Fact]
    public void ResetsHandlerAndGlobalActivationCounts()
    {
        // Arrange
        var handler = new HandlerEffectGroup(new GameCharacterId(), 0);
        var global = new GlobalEffectGroup("T-001", 0);
        var repository = new AbilityRepository();
        
        repository.RegisterHandlerActivationCount(handler, new(ResetEvent.TurnEnd, 0));
        repository.RegisterGlobalActivationCount(global, new(ResetEvent.TurnEnd, 0));

        // Act
        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        
        // Assert
        Assert.True(result);
        Assert.Equal(0, repository.CheckHandlerActivationCount(handler));
    }

    [Fact]
    public void ResetActivationCountsShouldDecrementHandlerCountdownThenReset()
    {
        var group = new HandlerEffectGroup(new GameCharacterId(), 0);
        var repository = new AbilityRepository();
        repository.RegisterHandlerActivationCount(group, new(ResetEvent.TurnEnd, 1));

        // Act - First Reset
        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        
        // Assert - First Reset
        Assert.False(result);
        Assert.Equal(1, repository.CheckHandlerActivationCount(group));

        // Act - Second Reset
        result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        
        // Assert - Second Reset
        Assert.True(result);
        Assert.Equal(0, repository.CheckHandlerActivationCount(group));
    }
    
    [Fact]
    public void ResetActivationCounts_ShouldDecrementGlobalCountdown_ThenReset()
    {
        var group = new GlobalEffectGroup("T-001", 0);
        var repository = new AbilityRepository();
        repository.RegisterGlobalActivationCount(group, new(ResetEvent.TurnEnd, 1));
        
        // Act - First reset
        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        
        // Assert - First Reset
        Assert.False(result);
        Assert.Equal(1, repository.CheckGlobalActivationCount(group));

        // Act - Second Reset
        result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        
        // Assert - Second Reset
        Assert.True(result);
        Assert.Equal(0, repository.CheckGlobalActivationCount(group));
    }

    [Fact]
    public void ReturnsFalse_WhenNothingToReset()
    {
        // Arrange
        var repository = new AbilityRepository();
        
        // Act
        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        
        // Assert
        Assert.False(result);
    }
}