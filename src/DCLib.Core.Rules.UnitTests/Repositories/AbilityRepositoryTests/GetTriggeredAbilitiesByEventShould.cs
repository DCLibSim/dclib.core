namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.AbilityRepository;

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
            Event = TriggerEvent.Played,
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
            Event = TriggerEvent.AttackDeclaration,
        });

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void DoesNotReturnNoneEventAbilityWhenQueryingOtherEvent()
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
            Event = TriggerEvent.None,
        });

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void DoesNotReturnNoneEventAbilityWhenQueryingNoneEvent()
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
            Event = TriggerEvent.None,
        });

        // Act
        var result = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.None);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void AddsAbilityToMainListAndEventSpecificList()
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
            Handler = new GameCharacterId(),
            Event = TriggerEvent.Played,
        });

        // Assert
        Assert.NotNull(repository.GetRegisteredAbilityById(abilityId));
        
        var eventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);
        Assert.Single(eventAbilities, a => a.AbilityIdentifier == abilityId);
    }

    [Fact]
    public void DoesNotAddAbilityWithNoneEventToEventSpecificList()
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
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        // Assert
        Assert.NotNull(repository.GetRegisteredAbilityById(abilityId));
        
        var noneEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.None);
        Assert.Empty(noneEventAbilities);
    }

    [Fact]
    public void DoesNotAddAbilityWithNoneEventToAnyOtherEventList()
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
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        // Assert
        var playedEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);
        Assert.Empty(playedEventAbilities);
        
        var attackDeclarationEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.AttackDeclaration);
        Assert.Empty(attackDeclarationEventAbilities);
    }

    [Fact]
    public void AddsMultipleNoneEventAbilitiesToMainList()
    {
        // Arrange
        var abilityId1 = Guid.NewGuid();
        var abilityId2 = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        // Act
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId1,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId2,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        // Assert
        Assert.NotNull(repository.GetRegisteredAbilityById(abilityId1));
        Assert.NotNull(repository.GetRegisteredAbilityById(abilityId2));
        
        var noneEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.None);
        Assert.Empty(noneEventAbilities);
    }

    [Fact]
    public void AddsNoneEventAbilityAlongsideOtherEventAbilities()
    {
        // Arrange
        var noneAbilityId = Guid.NewGuid();
        var playedAbilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        // Act
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = noneAbilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        repository.AddAbility(new Ability
        {
            AbilityIdentifier = playedAbilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.Played,
        });

        // Assert
        Assert.NotNull(repository.GetRegisteredAbilityById(noneAbilityId));
        Assert.NotNull(repository.GetRegisteredAbilityById(playedAbilityId));
        
        var playedEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);
        Assert.Single(playedEventAbilities, a => a.AbilityIdentifier == playedAbilityId);
        
        var noneEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.None);
        Assert.Empty(noneEventAbilities);
    }

    [Fact]
    public void RemovingNoneEventAbilityDoesNotAffectNoneEventLookup()
    {
        // Arrange
        var abilityId1 = Guid.NewGuid();
        var abilityId2 = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId1,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId2,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        // Act
        repository.RemoveAbility(abilityId1);

        // Assert
        var ability1 = repository.GetAbilityById(abilityId1);
        var ability2 = repository.GetRegisteredAbilityById(abilityId2);
        Assert.Null(ability1);
        Assert.NotNull(ability2);
        
        var noneEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.None);
        Assert.Empty(noneEventAbilities);
    }

    [Fact]
    public void RemovingNoneEventAbilityDoesNotAffectOtherEventLookups()
    {
        // Arrange
        var noneAbilityId = Guid.NewGuid();
        var playedAbilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = noneAbilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        repository.AddAbility(new Ability
        {
            AbilityIdentifier = playedAbilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.Played,
        });

        // Act
        repository.RemoveAbility(noneAbilityId);

        // Assert
        var playedEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.Played);
        Assert.Single(playedEventAbilities, a => a.AbilityIdentifier == playedAbilityId);
        
        var attackDeclarationEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.AttackDeclaration);
        Assert.Empty(attackDeclarationEventAbilities);
    }

    [Fact]
    public void RemovingNoneEventAbilityDoesNotAffectOtherNoneEventAbilities()
    {
        // Arrange
        var abilityId1 = Guid.NewGuid();
        var abilityId2 = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId1,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        repository.AddAbility(new Ability
        {
            AbilityIdentifier = abilityId2,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        // Act
        repository.RemoveAbility(abilityId1);

        // Assert
        var ability1 = repository.GetAbilityById(abilityId1);
        var ability2 = repository.GetRegisteredAbilityById(abilityId2);
        Assert.Null(ability1);
        Assert.NotNull(ability2);
        
        var noneEventAbilities = repository.GetTriggeredAbilitiesByEvent(TriggerEvent.None);
        Assert.Empty(noneEventAbilities);
    }
    
    
    [Fact]
    public void ReturnsAllAbilitiesIncludingNoneEvent()
    {
        // Arrange
        var noneAbilityId = Guid.NewGuid();
        var playedAbilityId = Guid.NewGuid();
        var repository = new AbilityRepository();
        
        repository.AddAbility(new Ability
        {
            AbilityIdentifier = noneAbilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.None,
        });

        repository.AddAbility(new Ability
        {
            AbilityIdentifier = playedAbilityId,
            AbilityType = AbilityType.Triggered,
            Source = new GameCardId(), OriginalSource = new GameCardId(),
            Handler = new GameCharacterId(),
            Event = TriggerEvent.Played,
        });

        // Act
        var noneAbility = repository.GetRegisteredAbilityById(noneAbilityId);
        var playedAbility = repository.GetRegisteredAbilityById(playedAbilityId);

        // Assert
        Assert.NotNull(noneAbility);
        Assert.NotNull(playedAbility);
    }
}
