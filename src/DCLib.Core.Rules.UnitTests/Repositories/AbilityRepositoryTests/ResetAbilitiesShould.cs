namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;

public sealed class ResetAbilitiesShould
{
    [Fact]
    public void ResetsAbilitiesForTriggerEvent()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Triggered,
            Event = TriggerEvent.Played,
            ResetInformation = new(ResetEvent.TurnEnd,0),
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        });

        // Act
        var resetAbilities = repository.ResetAbilities(ResetEvent.TurnEnd);

        // Assert
        Assert.Single(resetAbilities, a => a.AbilityIdentifier == abilityId);
        Assert.Empty(repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played));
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
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        };

        repo.AddAbility(ability);
        var reset = repo.ResetAbilities(ResetEvent.TurnEnd);

        Assert.Empty(reset);
        Assert.Single(repo.GetContinuousAbilities(), a => a.AbilityIdentifier == ability.AbilityIdentifier);
    }

    [Fact]
    public void DecrementCountdownAndRemoveWhenZero()
    {
        // Arrange
        var abilityToRemove = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Event = TriggerEvent.Played,
            ResetInformation = new(ResetEvent.TurnEnd,0),
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        };
        var abilityToDecrement = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Event = TriggerEvent.Played,
            ResetInformation = new(ResetEvent.TurnEnd,1),
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(abilityToRemove);
        repository.AddAbility(abilityToDecrement);

        // Act - First reset
        var result1 = repository.ResetAbilities(ResetEvent.TurnEnd);

        // Assert - First reset
        // First reset - countdown decremented, ability not removed
        Assert.Contains(result1, a => a.AbilityIdentifier == abilityToRemove.AbilityIdentifier);
        Assert.Null(repository.GetAbilityById(abilityToRemove.AbilityIdentifier));
        Assert.NotNull(repository.GetAbilityById(abilityToDecrement.AbilityIdentifier));
        
        // Act - Second reset
        var result2 = repository.ResetAbilities(ResetEvent.TurnEnd);
        
        // Assert - Second reset
        Assert.DoesNotContain(result2, a => a.AbilityIdentifier == abilityToRemove.AbilityIdentifier);
        Assert.Contains(result2, a => a.AbilityIdentifier == abilityToDecrement.AbilityIdentifier);
        Assert.Null(repository.GetAbilityById(abilityToRemove.AbilityIdentifier));
        Assert.Null(repository.GetAbilityById(abilityToDecrement.AbilityIdentifier));
    }

    [Fact]
    public void ResetAbilitiesMultipleResetEventsDecrementsSeparately()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Event = TriggerEvent.Played,
            ResetInformation = new(ResetEvent.TurnEnd|ResetEvent.BattleEnd,1),
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        // Reset only one event
        var resetResult = repository.ResetAbilities(ResetEvent.BattleEnd).ToList();
        Assert.Empty(resetResult);
        Assert.NotNull(repository.GetAbilityById(ability.AbilityIdentifier));

        // Reset the other event - should remove the ability now
        resetResult = repository.ResetAbilities(ResetEvent.TurnEnd).ToList();
        Assert.Single(resetResult);
        Assert.Equal(ability.AbilityIdentifier, resetResult.Single().AbilityIdentifier);
        Assert.Null(repository.GetAbilityById(ability.AbilityIdentifier));
    }
}