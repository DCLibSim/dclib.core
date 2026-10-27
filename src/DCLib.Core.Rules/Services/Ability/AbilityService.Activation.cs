namespace DCLib.Core.Rules.Services.Ability;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

internal sealed partial class AbilityService
{
    public bool ActivateAbility(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
        return ActivateAbility(ability);
    }

    public bool ActivateAbility(RegisteredAbility ability, EventProperties? properties = null)
    {
        // Only activated, triggered, or immediate abilities can be activated.
        if (ability.AbilityType is not (AbilityType.Activated or AbilityType.Triggered or AbilityType.Immediate or AbilityType.Security or AbilityType.Counter))
        {
            throw new ArgumentOutOfRangeException($"Ability type {ability.AbilityType} not supported.");
        }
        
        // Check that the handler is allowed to activate the ability, and there is no applied effect that prevents activation.
        var handler = queryAbilityService.GetHandler(ability);
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        var playerCannotActivate = appliedEffectService.GetAppliedEffectsForPlayer(handlerPlayer, AppliedEffect.CannotActivate)
            .Any(effect => appliedEffectService.GetAbilityValue(effect, null, null, handlerPlayer, ability.AbilityIdentifier) is > 0);
        if (playerCannotActivate)
        {
            return false;
        }
        
        // Check that the specific handler is allowed to activate the ability, and there is no applied effect that prevents activation for that handler.s
        var handlerCannotActivate = handler.Match(
            onCharacter: character => appliedEffectService.GetAppliedEffectsForCharacter(character, AppliedEffect.CannotActivate)
                .Any(effect => appliedEffectService.GetAbilityValue(effect, null, character, handlerPlayer, ability.AbilityIdentifier) is > 0),
            onPlayer: _ => false,
            onCard: card => appliedEffectService.GetAppliedEffectsForCard(card, AppliedEffect.CannotActivate)
                .Any(effect => appliedEffectService.GetAbilityValue(effect, card, null, handlerPlayer, ability.AbilityIdentifier) is > 0));
        if (handlerCannotActivate)
        {
            return false;
        }
        
        // Check that the ability is still registered, and has not been unregistered by the copying ability.
        if (abilityRepository.GetRegisteredAbilityById(ability.AbilityIdentifier) is null)
        {
            return false;
        }

        // Check the ability's handler is in its correct location.
        // It should not check its condition, as direct activation will skip the trigger condition check.
        if (!queryAbilityService.IsHandlerInLocation(ability))
        {
            return false;
        }

        var (handlerGroup, globalGroup, count, resetEvent) = queryAbilityService.GetAbilityActivationCountInformation(ability);
        if ((globalGroup is not null &&
             abilityRepository.CheckGlobalActivationCount(globalGroup) >= count) ||
            (handlerGroup is not null &&
             abilityRepository.CheckHandlerActivationCount(handlerGroup) >= count))
        {
            return false;
        }
        
        // Check the activation condition has been fulfilled.
        if (!ability.Activation(
            ability.AbilityIdentifier,
            handlerPlayer,
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.TriggerEvent,
            properties?.ReasonAbility,
            properties is not null ? queryAbilityService.GetReasonPlayer(properties) : null))
        {
            return false;
        }

        // Update the activation details of the ability (e.g. count limit, and etc.).
        activatingEffects.AddLast(ability);
        if (globalGroup is not null)
        {
            abilityRepository.RegisterGlobalActivationCount(globalGroup, new(resetEvent, 0));
        }
        else if (handlerGroup is not null)
        {
            // If the ability is registered to a card, but activated by a character we need to also attach a character
            var inferredHandler = queryAbilityService.GetHandler(ability);
            var attachedCharacter = ability.Handler != inferredHandler && inferredHandler.IsCharacter
                ? inferredHandler.AsCharacter
                : null as GameCharacterId?;
            abilityRepository.RegisterHandlerActivationCount(handlerGroup, new(resetEvent, 0), attachedCharacter);
        }

        // If there is no operation to activate, then we simply return false.
        if (ability.Operation is null)
        {
            return false;
        }

        ability.Operation(
            ability.AbilityIdentifier,
            handlerPlayer,
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.ReasonAbility,
            properties is not null ? queryAbilityService.GetReasonPlayer(properties) : null);

        activatingEffects.Remove(ability);
        return true;
    }
}
