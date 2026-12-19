namespace DCLib.Core.Rules.AtomicActions.Character;

using AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.DerivedAbilityServices.Activate;
using InterruptiveHandler;

/// <summary>
/// A service for handling atomic game state changes (suspending) that are used by other more complex game state actions (e.g. attacking).
/// </summary>
internal sealed class CharacterActionService : ICharacterActionService
{
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public CharacterActionService(
        IAbilityActivateService abilityActivateService,
        IAppliedEffectService appliedEffectService,
        IInterruptiveHandler interruptiveHandler,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.abilityActivateService = abilityActivateService;
        this.appliedEffectService = appliedEffectService;
        this.interruptiveHandler = interruptiveHandler;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public async Task<bool> Suspend(GameCharacter character, Reason passedReason = Reason.None, CancellationToken cancellationToken = default)
    {
        return await Suspend([character], cancellationToken: cancellationToken) > 0;
    }

    public async Task<int> Suspend(HashSet<GameCharacter> characters, Reason passedReason = Reason.None, CancellationToken cancellationToken = default)
    {
        var (reasonAbility, reasonPlayer, executingReason) = abilityActivateService.GetExecutingReasonProperties();
        var reason = executingReason | passedReason;
        // Get all characters that aren't affected by a 'Cannot Suspend' effect.
        var suspendableCharacters = characters
            // A character that is already suspended cannot be suspended again. 
            .Where(c => c.Suspended is not Position.Suspended)
            // Make sure all the characters we are attempting to suspend are not affected by a 'Cannot Suspend' effect that affects the reason they are suspending.
            .Where(c => !appliedEffectService.ExistsAppliedEffectFor(c.Id, [AppliedEffect.CannotSuspend], null, null, null, reasonAbility?.AbilityIdentifier, reason))
            .ToList();

        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Suspended],
            TargetCards = [],
            TargetCharacters = [.. suspendableCharacters.Select(c => c.Id)],
            TargetPlayer = null,
            EventReason = reason is Reason.None ? Reason.Rule : reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
        };

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction)
        {
            return 0;
        }
        
        suspendableCharacters = [.. suspendableCharacters.Where(c => !interruptResult.CancelledOnCharacters.Contains(c.Id))];
        if (suspendableCharacters.Count == 0)
        {
            return 0;
        }
        
        // Only the characters that passed the applied effect check and were not cancelled by an interrupt are suspended.
        var suspendedCharacters = new List<GameCharacter>();
        foreach (var character in suspendableCharacters)
        {
            character.Suspended = Position.Suspended;
            suspendedCharacters.Add(character);
        }

        var filteredEventProperties = eventProperties with { TargetCharacters = [.. suspendedCharacters.Select(c => c.Id)] };

        // The event records what caused the suspension. If nothing is executing, it was done by the rules.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEventProperties, cancellationToken);
        return suspendedCharacters.Count;
    }
    
    public async Task<bool> Unsuspend(GameCharacter character, Reason reason = Reason.None, CancellationToken cancellationToken = default)
    {
        return await Unsuspend([character], reason, cancellationToken) > 0;
    }

    public async Task<int> Unsuspend(IEnumerable<GameCharacter> characters, Reason reason = Reason.None, CancellationToken cancellationToken = default)
    {
        var (reasonAbility, reasonPlayer, executingReason) = abilityActivateService.GetExecutingReasonProperties();
        var fullReason = executingReason | reason;
        var unsuspendableCharacters = characters
            // A character that is already suspended cannot be suspended again. 
            .Where(c => c.Suspended is not Position.Unsuspended)
            // Make sure all the characters we are attempting to suspend are not affected by a 'Cannot Suspend' effect that affects the reason they are suspending.
            .Where(c => !appliedEffectService.ExistsAppliedEffectFor(c.Id, [AppliedEffect.CannotUnsuspend], null, null, null, reasonAbility?.AbilityIdentifier, reason))
            .ToList();
        
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Unsuspend],
            TargetCharacters = [.. unsuspendableCharacters.Select(c => c.Id)],
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            EventReason = fullReason,
        };
        
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction)
        {
            return 0;
        }
        
        unsuspendableCharacters = [.. unsuspendableCharacters.Where(c => !interruptResult.CancelledOnCharacters.Contains(c.Id))];
        if (unsuspendableCharacters.Count == 0)
        {
            return 0;
        }
        
        // Only the characters that passed the applied effect check and were not cancelled by an interrupt are suspended.
        var unsuspendedCharacters = new List<GameCharacter>();
        foreach (var character in unsuspendableCharacters)
        {
            character.Suspended = Position.Unsuspended;
            unsuspendedCharacters.Add(character);
        }

        var filteredEventProperties = eventProperties with { TargetCharacters = [.. unsuspendedCharacters.Select(c => c.Id)] };

        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEventProperties, cancellationToken);
        return unsuspendedCharacters.Count;
    }
}