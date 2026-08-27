namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

public sealed class GetTriggeredAbilitiesByEventShould
{
    [Fact]
    public void ReturnsAllTriggeredAbilitiesForEvent()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event =  TriggerEvent.Played,
        });

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Single(result, a => a.AbilityIdentifier == abilityId);
    }
    
    [Fact]
    public void DoesNotReturnTriggeredAbilityForOtherEvent()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event =  TriggerEvent.AttackDeclaration,
        });

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Empty(result);
    }
}