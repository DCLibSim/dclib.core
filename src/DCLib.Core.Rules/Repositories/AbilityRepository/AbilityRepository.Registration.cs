namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Rules.Models;

internal partial class AbilityRepository
{
    public int CompareContinuousRegisteredOrder(AbilityId xAbilityIdentifier, AbilityId yAbilityIdentifier)
    {
        // Find the indexes of each ability, if it's not been found, then it gets -1 which comes first.
        var xIndex = continuousAbilities.FindIndex(x => x.AbilityIdentifier == xAbilityIdentifier);
        var yIndex = continuousAbilities.FindIndex(x => x.AbilityIdentifier == yAbilityIdentifier);
        return xIndex.CompareTo(yIndex);
    }

    public AbilityId CreateAbility(AbilityHandler source, GameCardId originalSource)
    {
        var abilityId = new AbilityId();
        var ability = new Ability
        {
            AbilityIdentifier = abilityId,
            Source = source,
            OriginalSource = originalSource,
            Handler = null
        };
        unregisteredAbilities[abilityId] = ability;
        return abilityId;
    }

    public AbilityId CreateAbility(GameCardId source)
    {
        var abilityId = new AbilityId();
        var ability = new Ability
        {
            AbilityIdentifier = abilityId,
            Source = source,
            OriginalSource = source,
            Handler = null
        };
        unregisteredAbilities[abilityId] = ability;
        return abilityId;
    }

    public AbilityId CloneAbility(AbilityId abilityId, AbilityHandler? abilityHandler = null)
    {
        var originalAbility = GetRegisteredAbilityById(abilityId) ?? unregisteredAbilities.GetValueOrDefault(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}' to clone.");

        var clonedAbility = new Ability
        {
            AbilityIdentifier = new AbilityId(),
            OriginalSource = originalAbility.OriginalSource,
            Source = abilityHandler ?? originalAbility.Source,
            Handler = null,
            AbilityType = originalAbility.AbilityType,
            AbilityTypeModifier = originalAbility.AbilityTypeModifier,
            ActivationLimit = originalAbility.ActivationLimit,
            CategoryTiming = originalAbility.CategoryTiming,
            CategoryKeywordAbility = originalAbility.CategoryKeywordAbility,
            CategoryKeywordEffect = originalAbility.CategoryKeywordEffect,
            CategoryEffectIcon = originalAbility.CategoryEffectIcon,
            Description = originalAbility.Description,
            Properties = originalAbility.Properties,
            Event = originalAbility.Event,
            ResetInformation = originalAbility.ResetInformation,
            Location = originalAbility.Location,
            Condition = originalAbility.Condition,
            Activation = originalAbility.Activation,
            Operation = originalAbility.Operation,
            Effect = originalAbility.Effect,
            Value = originalAbility.Value,
            Target = originalAbility.Target,
            TargetLocation = originalAbility.TargetLocation,
            ReasonModifier = originalAbility.ReasonModifier,
            Label = originalAbility.Label,
            LabelObject = originalAbility.LabelObject
        };

        unregisteredAbilities[clonedAbility.AbilityIdentifier] = clonedAbility;
        return clonedAbility.AbilityIdentifier;
    }
    
    public bool IsRegistered(AbilityId abilityId)
    {
        return (continuousAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || activatedAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || triggeredAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || immediateAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || procedureAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || securityAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || counterAbilities.Any(a => a.AbilityIdentifier == abilityId)
                || eventHooks.Any(a => a.AbilityIdentifier == abilityId));
    }

    public AbilityId RegisterAbility(AbilityId abilityId, AbilityHandler handler)
    {
        if (!unregisteredAbilities.Remove(abilityId, out var ability))
        {
            throw new ArgumentOutOfRangeException($"Could not find unregistered ability '{abilityId}' to register.");
        }

        var registeredAbility = new RegisteredAbility(ability, handler)
        {
            AbilityIdentifier = abilityId,
            Source = ability.Source,
            OriginalSource = ability.OriginalSource,
        };
        switch (ability.AbilityType)
        {
            case AbilityType.Continuous:
                continuousAbilities.Add(registeredAbility);
                break;
            case AbilityType.Procedure:
                // Procedure abilities can only be registered to Cards, and not Characters or Players.
                if (!handler.IsCard)
                {
                    // TODO: Check whether this should be an error message, warning, or script error instead of a Rules Engine error, or Log Error.
                    throw new InvalidGameOperationException($"Cannot register a procedure ability '{abilityId}' to a non-card handler '{handler}'.");
                }
                
                procedureAbilities.Add(registeredAbility);
                break;
            case AbilityType.Manual:
                activatedAbilities.Add(registeredAbility);
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Add(registeredAbility);
                break;
            case AbilityType.Immediate:
                immediateAbilities.Add(registeredAbility);
                break;
            case AbilityType.Counter:
                counterAbilities.Add(registeredAbility);
                break;
            case AbilityType.Security:
                // Security abilities can only be registered to Cards, and not Characters or Players.
                if (!handler.IsCard)
                {
                    // TODO: Check whether this should be an error message, warning, or script error instead of a Rules Engine error, or Log Error.
                    throw new InvalidGameOperationException($"Cannot register a security ability '{abilityId}' to a non-card handler '{handler}'.");
                }
                
                securityAbilities.Add(registeredAbility);
                break;
            case AbilityType.EventHook:
                eventHooks.Add(registeredAbility);
                break;
            case AbilityType.Unknown:
            default:
                throw new ArgumentOutOfRangeException(nameof(ability.AbilityType), "Cannot register an ability without an Ability Type.");
        }
        
        // Set up reset events for the ability.
        if (ability.ResetInformation.ResetEvent <= 0)
        {
            return abilityId;
        }
        
        foreach (var resetEvent in ability.GetResetEventsForAbility())
        {
            abilitiesToReset[resetEvent].Add(ability.AbilityIdentifier);
        }
        
        if (ability.ResetInformation.Countdown > 0 && !abilityResetCountdown.TryAdd(ability.AbilityIdentifier, ability.ResetInformation.Countdown))
        {
            abilityResetCountdown[ability.AbilityIdentifier] = ability.ResetInformation.Countdown;
        }
        
        return abilityId;
    }

    /// <summary>
    /// Adds an ability to the repository. If the ability has a handler, it is registered; otherwise, it is added as unregistered.
    /// </summary>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability)
    {
        if (ability.Handler != null)
        {
            // Only register if AbilityType is valid
            if (ability.AbilityType == AbilityType.Unknown)
            {
                return;
            }
            // Register it
            unregisteredAbilities[ability.AbilityIdentifier] = ability;
            RegisterAbility(ability.AbilityIdentifier, ability.Handler.Value);
        }
        else
        {
            // Add as unregistered
            unregisteredAbilities[ability.AbilityIdentifier] = ability;
        }
    }

    public bool RemoveAbility(AbilityId abilityId)
    {
        if (unregisteredAbilities.Remove(abilityId))
        {
            return true;
        }
        
        var ability = GetRegisteredAbilityById(abilityId);
        return ability is not null && ResetAbility(ability);
    }

    public IEnumerable<RegisteredAbility> ResetAbilities(ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var resetList = new List<RegisteredAbility>();
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the list.
            var resetListIds = abilitiesToReset[singleResetEvent].Where(ReduceResetCountdown).ToList();
            if (resetListIds.Count == 0)
            {
                continue;
            }

            var resetAbilityList = resetListIds.Select(GetRegisteredAbilityById).OfType<RegisteredAbility>();
            var successfulResets = resetAbilityList.Where(ResetAbility);
            resetList.AddRange(successfulResets);
        }

        return resetList;
    }

    public IEnumerable<RegisteredAbility> ResetAbilitiesForHandlers(IEnumerable<AbilityHandler> handlers, ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var resetList = new List<RegisteredAbility>();
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the list.
            var resetListIds = abilitiesToReset[singleResetEvent]
                .Where(IsHandlerToReset)
                .Where(ReduceResetCountdown)
                .ToList();
            if (resetListIds.Count == 0)
            {
                continue;
            }

            var resetAbilityList = resetListIds.Select(GetRegisteredAbilityById).OfType<RegisteredAbility>();
            var successfulResets = resetAbilityList.Where(ResetAbility);
            resetList.AddRange(successfulResets);
        }

        return resetList;

        bool IsHandlerToReset(AbilityId abilityId)
        {
            // Make sure that the ability's handler belongs to the handler list.
            var ability = GetRegisteredAbilityById(abilityId);
            return ability is not null && handlers.Contains(ability.Handler);
        }
    }

    public bool ResetAbility(RegisteredAbility ability)
    {
        if (ability.ResetInformation.ResetEvent > 0)
        {
            // Remove the ability's reset countdown even if it hasn't met the reset countdown requirement.
            abilityResetCountdown.Remove(ability.AbilityIdentifier);

            // Remove the ability from all of its registered reset events.
            foreach (var resetEvent in ability.GetResetEventsForAbility())
            {
                abilitiesToReset[resetEvent].Remove(ability.AbilityIdentifier);
            }
        }

        // Remove the ability from its corresponding list.
        return ability.AbilityType switch
        {
            AbilityType.Continuous => continuousAbilities.Remove(ability),
            AbilityType.Manual => activatedAbilities.Remove(ability),
            AbilityType.Triggered => triggeredAbilities.Remove(ability),
            AbilityType.Immediate => immediateAbilities.Remove(ability),
            AbilityType.Procedure => procedureAbilities.Remove(ability),
            AbilityType.Security => securityAbilities.Remove(ability),
            AbilityType.Counter => counterAbilities.Remove(ability),
            _ => false,
        };
    }

    public bool UnregisterAbility(AbilityId abilityId)
    {
        var ability = GetRegisteredAbilityById(abilityId);
        if (ability is null || !ResetAbility(ability))
        {
            return false;
        }

        unregisteredAbilities[abilityId] = ability;
        return true;
    }

    private bool ReduceResetCountdown(AbilityId abilityId)
    {
        var resetCountdown = abilityResetCountdown.GetValueOrDefault(abilityId, 0);
        if (resetCountdown <= 0)
        {
            return true;
        }

        abilityResetCountdown[abilityId] -= 1;
        return false;
    }
}