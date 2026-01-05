namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Core.Repositories.AbilityRepository.Models;
using Data.Types;

public class RegisterGlobalActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void IncrementsGlobalCount_WhenCalled()
    {
        var group = new GlobalEffectGroup("T-001", 0);
        repository.RegisterGlobalActivationCount(group);

        // No direct getter, but can verify via ResetActivationCounts
        Assert.Equal(1, repository.CheckGlobalActivationCount(group)); // returns true since count > 0
    }

    [Fact]
    public void RegistersResetEvent_AndResetsCount()
    {
        var group = new GlobalEffectGroup("T-001", 0);
        repository.RegisterGlobalActivationCount(group, new(ResetEvent.TurnEnd, 0));

        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        Assert.True(result);
    }
}