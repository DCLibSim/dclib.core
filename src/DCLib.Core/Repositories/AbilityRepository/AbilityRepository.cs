namespace DCLib.Core.Repositories.AbilityRepository;

using System.Collections.Immutable;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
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
    /// Tracks abilities that must be reset for specific trigger events.
    /// </summary>
    private readonly Dictionary<TriggerEvent, List<AbilityId>> abilitiesToReset
        = Enum.GetValues<TriggerEvent>().ToDictionary(v => v, _ => new List<AbilityId>());

    private readonly Dictionary<HandlerEffectGroup, int> abilityActivationCount = new();
    
    private readonly Dictionary<TriggerEvent, List<HandlerEffectGroup>> abilityActivationResets = new();
    
    private readonly Dictionary<GlobalEffectGroup, int> globalActivationCount = new();
    
    private readonly Dictionary<TriggerEvent, List<GlobalEffectGroup>> globalActivationResets = new();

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

        if (ability.ResetEvent > 0)
        {
            foreach (var resetEvent in ability.GetResetEventsForAbility())
            {
                abilitiesToReset[resetEvent].Add(ability.AbilityIdentifier);
            }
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
    
    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, TriggerEvent resetEvent = TriggerEvent.None)
    {
        // Register the ability activation as 1, otherwise increment it if it has already been registered.
        if (!globalActivationCount.TryAdd(group, 1))
        {
            globalActivationCount[group] += 1;
        }
        
        // Set up the reset for this increment, if there is a reset value.
        if (resetEvent <= 0)
        {
            return true;
        }

        var resetEvents = Enum.GetValues<TriggerEvent>().Where(ev => (resetEvent & ev) > 0);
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

    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, TriggerEvent resetEvent = TriggerEvent.None)
    {
        // Register the ability activation as 1, otherwise increment it if it has already been registered.
        if (!abilityActivationCount.TryAdd(group, 1))
        {
            abilityActivationCount[group] += 1;
        }
        
        // Set up the reset for this increment, if there is a reset value.
        if (resetEvent <= 0)
        {
            return true;
        }

        var resetEvents = Enum.GetValues<TriggerEvent>().Where(ev => (resetEvent & ev) > 0);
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

    public IEnumerable<Ability> ResetAbilities(TriggerEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<TriggerEvent>().Where(ev => (resetEvent & ev) > 0);
        var resetList = new List<Ability>();
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the list.
            var resetListIds = abilitiesToReset[singleResetEvent].ToImmutableList();
            if (resetListIds.Count == 0)
            {
                continue;
            }
            
            var resetAbilityList = resetListIds.Select(GetAbilityById).OfType<Ability>();
            var successfulResets = resetAbilityList.Where(ResetAbility);
            resetList.AddRange(successfulResets);
        }

        return resetList;
    }

    public bool ResetActivationCounts(TriggerEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<TriggerEvent>().Where(ev => (resetEvent & ev) > 0);
        var countWasReset = false;
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the lists.
            var instanceResets = abilityActivationResets.GetValueOrDefault(singleResetEvent, []).ToImmutableList();
            var globalResets = globalActivationResets.GetValueOrDefault(singleResetEvent, []).ToImmutableList();
            if (instanceResets.Count == 0 && globalResets.Count == 0)
            {
                continue;
            }
            
            var successfulInstanceReset = instanceResets.Select(ResetHandlerActivationCount);
            var successfulGlobalReset = globalResets.Select(ResetGlobalActivationCount);
            countWasReset = successfulInstanceReset.Any(b => b) || successfulGlobalReset.Any(b => b);

        }

        return countWasReset;
    }

    private bool ResetAbility(Ability ability)
    {
        if (ability.ResetEvent <= 0)
        {
            return ability.AbilityType switch
            {
                AbilityType.Continuous => continuousAbilities.Remove(ability),
                AbilityType.Activated => activatedAbilities.Remove(ability),
                AbilityType.Triggered => triggeredAbilities.Remove(ability),
                AbilityType.Immediate => immediateAbilities.Remove(ability),
                _ => false,
            };
        }

        foreach (var resetEvent in ability.GetResetEventsForAbility())
        {
            abilitiesToReset[resetEvent].Remove(ability.AbilityIdentifier);
        }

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
        var activationCount = abilityActivationCount.GetValueOrDefault(group, 0);
        if (activationCount is 0)
        {
            return false;
        }
        
        // Set the activation count to 0 and remove all instances of the group's resets because any activation counts
        // requiring separate events per group's registration should instead be separate groups.
        // As such we are ignoring said complexity and zero-ing it out.
        abilityActivationCount[group] = 0;
        return abilityActivationResets.Values.Any(handlerEffectGroups => handlerEffectGroups.Remove(group)) || true;
    }

    private bool ResetGlobalActivationCount(GlobalEffectGroup group)
    {
        var activationCount = globalActivationCount.GetValueOrDefault(group, 0);
        if (activationCount is 0)
        {
            return false;
        }
        
        // Set the activation count to 0 and remove all instances of the group's resets because any activation counts
        // requiring separate events per group's registration should instead be separate groups.
        // As such we are ignoring said complexity and zero-ing it out.
        globalActivationCount[group] = 0;
        return globalActivationResets.Values.Any(handlerEffectGroups => handlerEffectGroups.Remove(group)) || true;
    }
}
