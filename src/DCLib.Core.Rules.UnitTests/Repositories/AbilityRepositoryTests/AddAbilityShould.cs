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
        var ability = new Ability
        {
            AbilityIdentifier = new AbilityId(),
            AbilityType = AbilityType.Continuous,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
        };
        var repository = new AbilityRepository();
        
        // Act
        var abilityId = repository.CreateAbility(new GameCardId());
        repository.RegisterAbility(abilityId, new GameInstanceId());

        // Assert
        Assert.Contains(ability, repository.GetContinuousAbilities());
    }

    [Fact]
    public void AddsActivatedAbilityToRepository()
    {
        // Arrange
        var ability = new RegisteredAbility()
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Activated,
            Source = new GameCardId(),
            OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
        };
        var repository = new AbilityRepository();
        
        // Act
        repository.AddAbility(ability);

        // Assert
        Assert.Contains(ability, repository.GetManualAbilities());
    }

    [Fact]
    public void AddsTriggeredAbilityToRepository()
    {
        // Arrange
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameInstanceId(),
            Event =  TriggerEvent.Played,
        };
        var repository = new AbilityRepository();
        
        // Act
        repository.AddAbility(ability);

        // Assert
        Assert.Contains(ability, repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played).Concat(repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Attack))); 
    }

    [Fact]
    public void AddsImmediateAbilityToRepository()
    {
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

        Assert.Contains(ability, repository.GetImmediateAbilitiesByEvent(TriggerEvent.Played).Concat(repository.GetImmediateAbilitiesByEvent(TriggerEvent.Attack)));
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