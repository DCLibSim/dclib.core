namespace DCLib.Core.Repositories.AbilityRepository;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Game.Models;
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

    public IEnumerable<Ability> GetTriggeredAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties eventProperties)
    {
        return triggeredAbilities[triggerEvent];
    }

    public IEnumerable<Ability> GetImmediateAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties eventProperties)
    {
        return immediateAbilities[triggerEvent];
    }

    public bool RemoveAbility(AbilityId abilityId)
    {
        var ability = GetAbilityById(abilityId);
        return ability is not null && ResetAbility(ability);
    }

    public IEnumerable<Ability> ResetAbilities(TriggerEvent triggerEvent)
    {
        var resetListIds = abilitiesToReset[triggerEvent];
        var resetList = new List<Ability>();
        foreach (var abilityId in resetListIds)
        {
            var ability = GetAbilityById(abilityId);
            if (ability is null || !ResetAbility(ability))
            {
                continue;
            }

            resetList.Add(ability);
        }
        
        return resetList;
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
}
