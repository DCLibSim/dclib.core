namespace DCLib.Core.Rules.Services.Ability;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

internal sealed partial class AbilityService
{
    public AbilityId CreateAbility(GameCard source, AbilityHandler handler)
    {
        var abilityId = abilityRepository.CreateAbility(source.GlobalId);
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    public AbilityId CreateAbility(AbilityHandler source, AbilityHandler handler, GameCard originalSource)
    {
        var abilityId = abilityRepository.CreateAbility(source, originalSource.GlobalId);
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    public AbilityId CreateAbility(GameCard source)
    {
        return abilityRepository.CreateAbility(source.GlobalId);
    }

    public AbilityId CreateAbility(GameCardId source, AbilityHandler handler)
    {
        var abilityId = abilityRepository.CreateAbility(source);
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    public AbilityId CreateAbility(AbilityHandler source, AbilityHandler handler, GameCardId originalSource)
    {
        var abilityId = abilityRepository.CreateAbility(source, originalSource);
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    public AbilityId CreateAbility(GameCardId source)
    {
        return abilityRepository.CreateAbility(source);
    }

    public AbilityId RegisterAbility(AbilityId abilityId, AbilityHandler handler)
    {
        return abilityRepository.RegisterAbility(abilityId, handler);
    }

    public void SetAbilityType(AbilityId abilityId, AbilityType abilityType)
    {
        abilityRepository.SetAbilityType(abilityId, abilityType);
    }

    public void SetEvent(AbilityId abilityId, TriggerEvent triggerEvent)
    {
        abilityRepository.SetEvent(abilityId, triggerEvent);
    }

    /// <summary>
    /// Sets the reason modifier used when the ability's operation triggers game events.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="reasonModifier">The reason to associate with events caused by the ability.</param>
    public void SetReasonModifier(AbilityId abilityId, Reason reasonModifier)
    {
        abilityRepository.SetReasonModifier(abilityId, (ulong)reasonModifier);
    }

    public RegisteredAbility? GetCurrentActivatingAbility()
    {
        return activatingEffects.LastOrDefault();
    }

    public StringIdentifier? GetAbilityDescription(RegisteredAbility ability)
    {
        return ability.Description;
    }

    public GameCard? GetHandlerCard(RegisteredAbility ability)
    {
        return queryAbilityService.GetHandler(ability)
            .Match(
                onCard: gameCardRepository.Get,
                onCharacter: characterId => gameCharacterRepository.GetTopCard(characterId) is { } topCard
                    ? gameCardRepository.Get(topCard)
                    : null,
                onPlayer: _ => null);
    }

    public Player GetHandlerPlayer(RegisteredAbility ability)
    {
        return queryAbilityService.GetHandlerPlayer(ability);
    }

    public GameCard? GetOriginalSourceCard(RegisteredAbility ability)
    {
        return gameCardRepository.Get(ability.OriginalSource);
    }
    
    public Ability GetAbilityById(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? abilityRepository.GetAbilityById(abilityId)
            ?? throw new InvalidOperationException($"Could not find an ability for {abilityId}");
    }

    public RegisteredAbility GetRegisteredAbilityById(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? throw new InvalidOperationException($"Could not find a registered ability for {abilityId}");
    }

    public GameCard? GetSourceCard(RegisteredAbility ability)
    {
        return ability.Source
            .Match<GameCard?>(
                gameCardRepository.Get,
                onCharacter: i => null,
                p => null);
    }
}
