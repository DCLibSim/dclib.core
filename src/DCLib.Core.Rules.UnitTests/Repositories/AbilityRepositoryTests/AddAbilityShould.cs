namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using System;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Models;
using Xunit;

public sealed class AddAbilityShould
{
    [Fact]
    public void AddsContinuousAbilityToRepository()
    {
        // Arrange
        var repository = new AbilityRepository();
        
        // Act
        var abilityId = repository.CreateAbility(new GameCardId());
        repository.SetAbilityType(abilityId, AbilityType.Continuous);
        repository.RegisterAbility(abilityId, new GameInstanceId());

        // Assert
        Assert.Single(repository.GetContinuousAbilities(), a => a.AbilityIdentifier == abilityId);
    }

    [Fact]
    public void AddsActivatedAbilityToRepository()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        // Act
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Activated,
            Source = new GameCardId(),
            OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
        });

        // Assert
        Assert.Single(repository.GetManualAbilities(), a => a.AbilityIdentifier == abilityId);
    }

    [Fact]
    public void AddsTriggeredAbilityToRepository()
    {
        // Arrange
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        // Act
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event =  TriggerEvent.Played,
        });

        // Assert
        Assert.Single(repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played), a => a.AbilityIdentifier == abilityId);
    }

    [Fact]
    public void AddsImmediateAbilityToRepository()
    {
        var abilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId,
            AbilityType = AbilityType.Immediate,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event = TriggerEvent.Played,
        });

        Assert.Single(repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played), a => a.AbilityIdentifier == abilityId);
    }
    
    [Fact]
    public void DoesNothing_WhenAbilityTypeIsInvalid()
    {
        var repo = new AbilityRepository();
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Unknown,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
        };

        repo.AddAbility(ability);

        Assert.Null(repo.GetAbilityById(ability.AbilityIdentifier));
        Assert.Empty(repo.GetContinuousAbilities());
        Assert.Empty(repo.GetManualAbilities());
    }
}