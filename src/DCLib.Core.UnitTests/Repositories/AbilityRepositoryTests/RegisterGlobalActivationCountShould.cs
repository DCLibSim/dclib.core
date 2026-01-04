namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Data.Types;
using Game.Models;

public class RegisterGlobalActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void IncrementsGlobalCount_WhenCalled()
    {
        var group = new GlobalEffectGroup("T-001", 0);
        repository.RegisterGlobalActivationCount(group);

        // No direct getter, but can verify via ResetActivationCounts
        Assert.True(repository.ResetActivationCounts(TriggerEvent.None)); // returns true since count > 0
    }

    [Fact]
    public void RegistersResetEvent_AndResetsCount()
    {
        var group = new GlobalEffectGroup("T-001", 0);
        repository.RegisterGlobalActivationCount(group, TriggerEvent.Attack);

        var result = repository.ResetActivationCounts(TriggerEvent.Attack);
        Assert.True(result);
    }
}