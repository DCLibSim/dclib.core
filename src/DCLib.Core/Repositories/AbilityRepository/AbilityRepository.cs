namespace DCLib.Core.Repositories.AbilityRepository;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using Models;

/// <summary>
/// A repository for managing abilities within the game.
/// Is only responsible for storing and retrieving abilities and their states.
/// Is not responsible for executing ability logic, including conditions or effects.
/// </summary>
internal sealed class AbilityRepository : IAbilityRepository
{
    /// <summary>
    /// A list of continuous abilities to track.
    /// </summary>
    private readonly List<Ability> continuousAbilities = [];

    /// <summary>
    /// A list of abilities that can be manually activated in an open game state.
    /// </summary>
    private readonly List<Ability> activatedAbilities = [];

    /// <summary>
    /// Triggered non-immediate abilities, organized by event.
    /// </summary>
    private readonly TriggeredAbilityList triggeredAbilities = [];

    /// <summary>
    /// Immediate abilities, organized by event.
    /// </summary>
    private readonly TriggeredAbilityList immediateAbilities = [];

    /// <summary>
    /// Tracks the abilities that will skip a number of resets.
    /// </summary>
    /// <remarks>
    /// Should be ignored when an ability is specifically called out to be removed.
    /// </remarks>
    private readonly Dictionary<AbilityId, int> abilityResetCountdown = new();

    /// <summary>
    /// Tracks abilities that must be reset for specific trigger events.
    /// </summary>
    private readonly Dictionary<ResetEvent, List<AbilityId>> abilitiesToReset
        = Enum.GetValues<ResetEvent>().ToDictionary(v => v, _ => new List<AbilityId>());

    /// <summary>
    /// Tracks how many times an ability has activated attached to a handler.
    /// </summary>
    private readonly Dictionary<HandlerEffectGroup, int> abilityActivationCount = new();

    /// <summary>
    /// Tracks the handler activation counts to skip a number of resets.
    /// </summary>
    private readonly Dictionary<HandlerEffectGroup, int> abilityActivationResetCountdown = new();
    
    /// <summary>
    /// Tracks the reset timing for activation counts attached to a handler.
    /// </summary>
    private readonly Dictionary<ResetEvent, HashSet<HandlerEffectGroup>> abilityActivationResets = new();
    
    /// <summary>
    /// Tracks how many times an ability has activated across all handlers.
    /// </summary>
    private readonly Dictionary<GlobalEffectGroup, int> globalActivationCount = new();

    /// <summary>
    /// Tracks the global effect group activation counts to skip a number of resets.
    /// </summary>
    private readonly Dictionary<GlobalEffectGroup, int> globalActivationResetCountdown = new();
    
    /// <summary>
    /// Tracks the reset timing for activation counts attached to a global effect group.
    /// </summary>
    private readonly Dictionary<ResetEvent, HashSet<GlobalEffectGroup>> globalActivationResets = new();

    public void AddAbility(Ability ability)
    {
        switch (ability.AbilityType)
        {
            case AbilityType.Continuous:
                continuousAbilities.Add(ability);
                break;
            case AbilityType.Activated:
                activatedAbilities.Add(ability);
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Add(ability);
                break;
            case AbilityType.Immediate:
                immediateAbilities.Add(ability);
                break;
            default:
                return;
        }

        if (ability.ResetInformation.ResetEvent <= 0)
        {
            return;
        }

        foreach (var resetEvent in ability.GetResetEventsForAbility())
        {
            abilitiesToReset[resetEvent].Add(ability.AbilityIdentifier);
        }

        if (ability.ResetInformation.Countdown > 0 && !abilityResetCountdown.TryAdd(ability.AbilityIdentifier, ability.ResetInformation.Countdown))
        {
            abilityResetCountdown[ability.AbilityIdentifier] = ability.ResetInformation.Countdown;
        }
    }

    public int CheckGlobalActivationCount(GlobalEffectGroup group)
    {
        return globalActivationCount.GetValueOrDefault(group, 0);
    }

    public int CheckHandlerActivationCount(HandlerEffectGroup group)
    {
        return abilityActivationCount.GetValueOrDefault(group, 0);
    }

    public Ability? GetAbilityById(AbilityId abilityId)
    {
        var activatedAbility = activatedAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (activatedAbility is not null)
        {
            return activatedAbility;
        }
        
        var continuousAbility = continuousAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (continuousAbility is not null)
        {
            return continuousAbility;
        }
        
        var triggeredAbility = triggeredAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (triggeredAbility is not null)
        {
            return triggeredAbility;
        }
        
        var immediateAbility = immediateAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        return immediateAbility;
    }

    public IEnumerable<Ability> GetContinuousAbilities() => continuousAbilities;

    public IEnumerable<Ability> GetManualAbilities() => activatedAbilities;

    public IEnumerable<Ability> GetTriggeredAbilitiesByEvent(TriggerEvent triggerEvent)
    {
        return triggeredAbilities[triggerEvent];
    }

    public IEnumerable<Ability> GetImmediateAbilitiesByEvent(TriggerEvent triggerEvent)
    {
        return immediateAbilities[triggerEvent];
    }
    
    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, ResetInformation? resetInformation = null)
    {
        // Register the ability activation as 1, otherwise increment it if it has already been registered.
        if (!globalActivationCount.TryAdd(group, 1))
        {
            globalActivationCount[group] += 1;
        }
        
        // Set up the reset for this increment, if there is a reset value.
        if (resetInformation is null || resetInformation.ResetEvent <= 0)
        {
            return true;
        }

        // Add the countdown or reset the countdown.
        if (resetInformation.Countdown > 0 && !globalActivationResetCountdown.TryAdd(group, resetInformation.Countdown))
        {
            globalActivationResetCountdown[group] = resetInformation.Countdown;
        }
        
        // Set up the reset events for the global effect group.
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetInformation.ResetEvent & ev) > 0);
        foreach (var singleResetEvent in resetEvents)
        {
            if (globalActivationResets.TryAdd(singleResetEvent, [group]))
            {
                continue;
            }

            globalActivationResets[singleResetEvent].Add(group);
        }

        return true;
    }

    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, ResetInformation? resetInformation = null)
    {
        // Register the ability activation as 1, otherwise increment it if it has already been registered.
        if (!abilityActivationCount.TryAdd(group, 1))
        {
            abilityActivationCount[group] += 1;
        }
        
        // Set up the reset for this increment, if there is a reset value.
        if (resetInformation is null || resetInformation.ResetEvent <= 0)
        {
            return true;
        }

        // Add the countdown or reset the countdown.
        if (resetInformation.Countdown > 0 && !abilityActivationResetCountdown.TryAdd(group, resetInformation.Countdown))
        {
            abilityActivationResetCountdown[group] = resetInformation.Countdown;
        }

        // Set up the reset events for the handler effect groups.
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetInformation.ResetEvent & ev) > 0);
        foreach (var singleResetEvent in resetEvents)
        {
            if (abilityActivationResets.TryAdd(singleResetEvent, [group]))
            {
                continue;
            }

            abilityActivationResets[singleResetEvent].Add(group);
        }

        return true;
    }

    public bool RemoveAbility(AbilityId abilityId)
    {
        var ability = GetAbilityById(abilityId);
        return ability is not null && ResetAbility(ability);
    }

    public IEnumerable<Ability> ResetAbilities(ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var resetList = new List<Ability>();
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the list.
            var resetListIds = abilitiesToReset[singleResetEvent].Where(ReduceResetCountdown).ToList();
            if (resetListIds.Count == 0)
            {
                continue;
            }
            
            var resetAbilityList = resetListIds.Select(GetAbilityById).OfType<Ability>();
            var successfulResets = resetAbilityList.Where(ResetAbility);
            resetList.AddRange(successfulResets);
        }

        return resetList;

        bool ReduceResetCountdown(AbilityId abilityId)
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

    public bool ResetActivationCounts(ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var countWasReset = false;
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the lists.
            var instanceResets = abilityActivationResets.GetValueOrDefault(singleResetEvent, []).Where(ReduceResetHandlerCountdown);
            var globalResets = globalActivationResets.GetValueOrDefault(singleResetEvent, []).Where(ReduceResetGlobalCountdown);
            if (!instanceResets.Any() && !globalResets.Any())
            {
                continue;
            }
            
            var successfulInstanceReset = instanceResets.Select(ResetHandlerActivationCount);
            var successfulGlobalReset = globalResets.Select(ResetGlobalActivationCount);
            countWasReset = successfulInstanceReset.Any(b => b) || successfulGlobalReset.Any(b => b);

        }

        return countWasReset;

        bool ReduceResetHandlerCountdown(HandlerEffectGroup group)
        {
            var resetCountdown = abilityActivationResetCountdown.GetValueOrDefault(group, 0);
            if (resetCountdown <= 0)
            {
                return true;
            }

            abilityActivationResetCountdown[group] -= 1;
            return false;
        }

        bool ReduceResetGlobalCountdown(GlobalEffectGroup group)
        {
            var resetCountdown = globalActivationResetCountdown.GetValueOrDefault(group, 0);
            if (resetCountdown <= 0)
            {
                return true;
            }

            globalActivationResetCountdown[group] -= 1;
            return false;
        }
    }

    private bool ResetAbility(Ability ability)
    {
        if (ability.ResetInformation.ResetEvent > 0)
        {
            // Remove the ability's reset countdown even if it hasn't met the reset countdown requirement.
            abilityResetCountdown.Remove(ability.AbilityIdentifier);

            // Remove the ability  from all of its registered reset events.
            foreach (var resetEvent in ability.GetResetEventsForAbility())
            {
                abilitiesToReset[resetEvent].Remove(ability.AbilityIdentifier);
            }
        }

        // Remove the ability from its corresponding list.
        return ability.AbilityType switch
        {
            AbilityType.Continuous => continuousAbilities.Remove(ability),
            AbilityType.Activated => activatedAbilities.Remove(ability),
            AbilityType.Triggered => triggeredAbilities.Remove(ability),
            AbilityType.Immediate => immediateAbilities.Remove(ability),
            _ => false,
        };
    }

    private bool ResetHandlerActivationCount(HandlerEffectGroup group)
    {
        // Remove the activation count entirely, and then remove all instances of the group because
        // groups should not mismatch with their reset events, or it's indicative of a greater issue.
        // As such we are ignoring said complexity and zero-ing it out.
        if (!abilityActivationCount.Remove(group))
        {
            return false;
        }
        
        // Remove the group's inclusion from any reset tracking.
        abilityActivationResetCountdown.Remove(group);
        foreach (var resetList in abilityActivationResets.Values)
        {
            resetList.Remove(group);
        }
        
        return true;
    }

    private bool ResetGlobalActivationCount(GlobalEffectGroup group)
    {
        // Remove the activation count entirely, and then remove all instances of the group because
        // groups should not mismatch with their reset events, or it's indicative of a greater issue.
        // As such we are ignoring said complexity and zero-ing it out.
        if (!globalActivationCount.Remove(group))
        {
            return false;
        }
        
        // Remove the group's inclusion from any reset tracking.
        globalActivationResetCountdown.Remove(group);
        foreach (var resetList in globalActivationResets.Values)
        {
            resetList.Remove(group);
        }
        
        return true;
    }
}
