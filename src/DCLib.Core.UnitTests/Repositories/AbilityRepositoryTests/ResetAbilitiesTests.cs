namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Data.Types;
using Game.Models;

public sealed class ResetAbilitiesTests
{
    [Fact]
    public void ResetsAbilitiesForTriggerEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            ResetEvent = TriggerEvent.Played,
            Source = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var resetAbilities = repository.ResetAbilities(TriggerEvent.Played);

        // Assert
        Assert.Contains(ability, resetAbilities);
        Assert.DoesNotContain(ability, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played));
    }
}