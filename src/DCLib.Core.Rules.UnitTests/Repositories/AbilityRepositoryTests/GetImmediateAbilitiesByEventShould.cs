namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

public sealed class GetImmediateAbilitiesByEventShould
{
    [Fact]
    public void ReturnsAllImmediateAbilitiesForEvent()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Immediate,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.Played,
        });

        // Act
        var result = repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Single(result, a => a.AbilityIdentifier == abilityId);
    }
    
    [Fact]
    public void DoesNotReturnImmediateAbilitiesForOtherEvent()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Immediate,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.SecurityAdded,
        });

        // Act
        var result = repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Empty(result);
    }
}