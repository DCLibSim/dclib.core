namespace DCLib.Core.Rules.AbilityActivationService.Activate;

using DCLib.Core.Rules.AbilityStateServices.AbilityStep;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;

internal sealed class AbilityActivateService : IAbilityActivateService
{
    // TODO: Change the integer value to map to other engine text strings.
    private const int ActivateAbilityString = 0; 
    
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityStepService abilityStepService;
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IGameMessageService gameMessageService;
    private readonly IQueryAbilityService queryAbilityService;

    private readonly List<AbilityId> activatingAbilities = new();

    public AbilityActivateService(
        IAbilityRepository abilityRepository,
        IAbilityStepService abilityStepService,
        IAppliedEffectService appliedEffectService,
        IGameMessageService gameMessageService,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityRepository = abilityRepository;
        this.abilityStepService = abilityStepService;
        this.appliedEffectService = appliedEffectService;
        this.gameMessageService = gameMessageService;
        this.queryAbilityService = queryAbilityService;
    }
    
    public async Task<bool> ActivateAbility(RegisteredAbility ability, EventProperties? properties = null, CancellationToken cancellationToken = default)
    {
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        
        // If the ability cannot be activated, or it has no operation to activate, it does not consume once per turn.
        if (!CanActivateAbility(ability, properties) || ability.Operation is null)
        {
            return false;
        }

        // If the ability is not mandatory, we ask the player if they want to activate it. If they decline, it does not consume once per turn.
        var isMandatory = queryAbilityService.IsMandatory(ability);
        if (!isMandatory)
        {
            var accept = await gameMessageService.ChooseYesNo(handlerPlayer, ActivateAbilityString);
            if (!accept)
            {
                return false;
            }
        }

        // Add the ability to the list of currently activating abilities.
        // This is done so that operations can infer their reason ability and reason player.
        // This is also for the purposes of immediate abilities to prevent the same ability from interrupting itself.
        activatingAbilities.Add(ability.AbilityIdentifier);
        try
        {
            await ability.Operation(
                ability.AbilityIdentifier,
                handlerPlayer,
                properties?.TargetCards ?? [],
                properties?.TargetCharacters ?? [],
                properties?.TargetPlayer,
                properties?.ReasonAbility,
                properties is not null ? queryAbilityService.GetReasonPlayer(properties) : null);
        }
        finally
        {
            activatingAbilities.Remove(ability.AbilityIdentifier);

            // Flush (discard, not execute) any steps the operation recorded but never executed itself.
            abilityStepService.Clear(ability.AbilityIdentifier);
        }
        
        return true;
    }
    
    public async Task<int> ActivateAbilities(Player player, IEnumerable<RegisteredAbility> abilitiesToActivate, EventProperties? eventProperties, CancellationToken cancellationToken = default)
    {
        if (abilitiesToActivate.Any(ability => !IsActivatableAbilityType(ability.AbilityType)))
        {
            throw new InvalidGameOperationException("Attempting to activate an ability that cannot be activated.");
        }

        if (!abilitiesToActivate.Any())
        {
            throw new InvalidGameOperationException("No abilities passed in to attempt activation.");
        }

        var activated = 0;
        var toComplete = abilitiesToActivate.ToDictionary(a => a.AbilityIdentifier);
        do
        {
            var abilityToActivate = toComplete.Count == 1
                ? abilitiesToActivate.Single().AbilityIdentifier
                : await gameMessageService.ChooseAbility(player, abilitiesToActivate.Select(a => a.AbilityIdentifier), cancellationToken: cancellationToken);
            var completeActivate = await ActivateAbility(toComplete[abilityToActivate!.Value], eventProperties, cancellationToken);
            if (completeActivate)
            {
                activated++;
            }

            toComplete.Remove(abilityToActivate.Value);
        } while (toComplete.Count > 0);

        return activated;
    }

    public async Task<bool> ActivateSingleAbilityFromOptions(Player player,
        IEnumerable<RegisteredAbility> abilitiesToActivate,
        EventProperties? eventProperties,
        bool cancellable = false,
        CancellationToken cancellationToken = default)
    {
        if (abilitiesToActivate.Any(ability => !IsActivatableAbilityType(ability.AbilityType)))
        {
            throw new InvalidGameOperationException("Attempting to activate an ability that cannot be activated.");
        }

        if (!abilitiesToActivate.Any())
        {
            throw new InvalidGameOperationException("No abilities passed in to attempt activation.");
        }

        var optionsMap = abilitiesToActivate.ToDictionary(a => a.AbilityIdentifier);
        var abilityToActivate = await gameMessageService.ChooseAbility(
            player: player,
            abilities: abilitiesToActivate.Select(a => a.AbilityIdentifier),
            cancellable: cancellable,
            cancellationToken: cancellationToken);
        if (abilityToActivate is null)
        {
            return false;
        }

        await ActivateAbility(optionsMap[abilityToActivate!.Value], eventProperties, cancellationToken);
        return true;
    }
    
    public bool CanActivateAbility(RegisteredAbility ability, EventProperties? properties = null)
    {
        // Only activated, triggered, or immediate abilities can be activated.
        if (!IsActivatableAbilityType(ability.AbilityType))
        {
            throw new ArgumentOutOfRangeException($"Ability type {ability.AbilityType} not supported.");
        }
        
        // Check that the handler is allowed to activate the ability, and there is no applied effect that prevents activation.
        var handler = queryAbilityService.GetHandler(ability);
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        var playerCannotActivate = appliedEffectService.GetAppliedEffectsForPlayer(handlerPlayer, AppliedEffect.CannotActivate)
            .Any(effect => appliedEffectService.GetAbilityValue(effect, null, null, handlerPlayer, ability.AbilityIdentifier, Reason.None) is > 0);
        if (playerCannotActivate)
        {
            return false;
        }
        
        // Check that the specific handler is allowed to activate the ability, and there is no applied effect that prevents activation for that handler.s
        var handlerCannotActivate = handler.Match(
            onCharacter: character => appliedEffectService.GetAppliedEffectsForCharacter(character, AppliedEffect.CannotActivate)
                .Any(effect => appliedEffectService.GetAbilityValue(effect, null, character, handlerPlayer, ability.AbilityIdentifier, Reason.None) is > 0),
            onPlayer: _ => false,
            onCard: card => appliedEffectService.GetAppliedEffectsForCard(card, AppliedEffect.CannotActivate)
                .Any(effect => appliedEffectService.GetAbilityValue(effect, card, null, handlerPlayer, ability.AbilityIdentifier, Reason.None) is > 0));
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
        // [Security] and [On Deletion] effects should have a Location value of Location.AllZones to allow them to work when self-deleting or self-removing.
        // So this should not affect force activating these abilities.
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
        if (!IsSatisfyActivationCondition(ability, properties))
        {
            return false;
        }

        // Update the activation details of the ability (e.g. count limit, and etc.).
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
        return ability.Operation is not null;
    }

    public RegisteredAbility? GetCurrentlyActivatingAbility()
    {
        if (activatingAbilities.Count == 0)
        {
            return null;
        }
        
        var currentAbility = activatingAbilities.Last();
        return queryAbilityService.GetRegisteredAbilityById(currentAbility);
    }
    
    public (RegisteredAbility? reasonAbility, Player? reasonPlayer, Reason reason) GetCurrentlyActivatingReasonProperties()
    {
        var currentAbility = GetCurrentlyActivatingAbility();
        if (currentAbility is null)
        {
            return (null, null, Reason.None);
        }

        var reason = queryAbilityService.GetEventReasonForAbility(currentAbility);
        return (currentAbility, queryAbilityService.GetHandlerPlayer(currentAbility), reason);
    }
    
    public bool IsActivating(AbilityId abilityId)
    {
        return activatingAbilities.Contains(abilityId);
    }

    private bool IsActivatableAbilityType(AbilityType abilityType)
    {
        return abilityType is AbilityType.Manual or AbilityType.Triggered or AbilityType.Counter or AbilityType.Immediate or AbilityType.Security;
    }
    
    private bool IsSatisfyActivationCondition(RegisteredAbility ability, EventProperties? properties)
    {
        if (ability.Activation is null)
        {
            return true;
        }

        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        var handler = queryAbilityService.GetHandler(ability);
        return ability.Activation(
            ability.AbilityIdentifier,
            handlerPlayer,
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.TriggerEvent,
            properties?.ReasonAbility,
            properties is not null ? queryAbilityService.GetReasonPlayer(properties) : null);
    }
}