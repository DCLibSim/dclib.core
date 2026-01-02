namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Data.Types;
using Game.Models;

public sealed class ResetAbilitiesShould
{
    [Fact]
    public void ResetsAbilitiesForTriggerEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Event = TriggerEvent.Played,
            ResetEvent = TriggerEvent.Attack,
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var resetAbilities = repository.ResetAbilities(TriggerEvent.Attack);

        // Assert
        Assert.Contains(ability, resetAbilities);
        Assert.DoesNotContain(ability, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played));
    }
    
    [Fact]
    public void ResetAbilitiesDoesNotRegisterResetEventIsZero()
    {
        var repo = new AbilityRepository();
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Continuous,
            ResetEvent = TriggerEvent.None,
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };

        repo.AddAbility(ability);
        var reset = repo.ResetAbilities(TriggerEvent.SecurityAdded);

        Assert.Empty(reset);
        Assert.Contains(ability, repo.GetContinuousAbilities());
    }
}