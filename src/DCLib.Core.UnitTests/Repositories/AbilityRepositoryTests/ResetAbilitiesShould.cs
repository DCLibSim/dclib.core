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
            ResetInformation = new(ResetEvent.TurnEnd,0),
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var resetAbilities = repository.ResetAbilities(ResetEvent.TurnEnd);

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
            ResetInformation = new(ResetEvent.None, 0),
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };

        repo.AddAbility(ability);
        var reset = repo.ResetAbilities(ResetEvent.TurnEnd);

        Assert.Empty(reset);
        Assert.Contains(ability, repo.GetContinuousAbilities());
    }
}