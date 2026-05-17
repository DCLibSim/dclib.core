namespace DCLib.Core.Rules.Services.AbilityService;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;

internal sealed partial class AbilityService
{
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

    public void SetDescription(AbilityId abilityId, StringIdentifier? description)
    {
        abilityRepository.SetDescription(abilityId, description);
    }

    public void SetLocation(AbilityId abilityId, Location location)
    {
        abilityRepository.SetLocation(abilityId, location);
    }

    public AbilityId? GetCurrentActivatingAbility()
    {
        return activatingEffects.LastOrDefault();
    }

    public StringIdentifier? GetAbilityDescription(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.Description;
    }

    public GameCardId? GetHandlerCard(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        return ability?.Handler
            .Match(
                onCard: c =>
                {
                    if (!ability.Location.HasFlag(Location.DigivolutionCard))
                    {
                        return c;
                    }

                    var character = gameCharacterRepository.GetCharacterFromCard(c);
                    return character?.TopCard ?? c;
                },
                onCharacter: gameCharacterRepository.GetTopCard,
                onPlayer: _ => null);
    }

    public Player GetHandlerPlayer(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId) ?? throw new InvalidOperationException("Could not find ability.");
        return GetHandlerPlayer(ability);
    }

    public GameCardId? GetOriginalSourceCard(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.OriginalSource;
    }

    public GameCardId? GetSourceCard(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?
            .Source
            .Match<GameCardId?>(
                c => c,
                onCharacter: i => null,
                p => null);
    }

    public void SetCondition(AbilityId abilityId, ConditionFunc condition)
    {
        abilityRepository.SetCondition(abilityId, condition);
    }

    public void SetActivation(AbilityId abilityId, ConditionFunc activation)
    {
        abilityRepository.SetActivation(abilityId, activation);
    }

    public void SetOperation(AbilityId abilityId, OperationFunc? operation)
    {
        abilityRepository.SetOperation(abilityId, operation);
    }

    public void SetEffect(AbilityId abilityId, AppliedEffect effect)
    {
        abilityRepository.SetEffect(abilityId, effect);
    }

    public void SetValue(AbilityId abilityId, Func<int>? value)
    {
        abilityRepository.SetValue(abilityId, value);
    }
}
