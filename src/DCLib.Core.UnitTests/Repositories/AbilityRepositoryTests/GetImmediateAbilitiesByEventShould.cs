namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using DCLib.Core.Game.Types;
using Game.Models;

public sealed class GetImmediateAbilitiesByEventShould
{
    [Fact]
    public void ReturnsAllImmediateAbilitiesForEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Immediate,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event = TriggerEvent.Played,
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Contains(ability, result);
    }
    
    [Fact]
    public void DoesNotReturnImmediateAbilitiesForOtherEvent()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Immediate,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event = TriggerEvent.SecurityAdded,
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Act
        var result = repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.DoesNotContain(ability, result);
    }
}