namespace DCLib.Core.Rules.Repositories.AbilityRepository.Models;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Models;

/// <summary>
/// A list of all registered abilities to retrieve from.
/// </summary>
internal sealed class AbilitySet
{
    /// <summary>
    /// A list of continuous abilities to track each time an event occurs.
    /// </summary>
    public List<RegisteredAbility> ContinuousAbilities { get; init; } = [];

    /// <summary>
    /// A list of activated abilities to track during the main phase.
    /// </summary>
    public List<RegisteredAbility> ActivatedAbilities { get; init; } = [];

    /// <summary>
    /// A list of triggered non-immediate abilities to retrieve from, when an event is called.
    /// </summary>
    public TriggeredAbilityList TriggeredAbilities { get; init; } = [];

    /// <summary>
    /// A list of immediate abilities to retrieve from, when an event is called.
    /// </summary>
    public TriggeredAbilityList ImmediateAbilities { get; init; } = [];

    /// <summary>
    /// A dictionary to track an ability that has been added to one of the above lists
    /// and needs to be reset (completely removed from the game).
    /// </summary>
    public Dictionary<ResetEvent, List<RegisteredAbility>> AbilitiesToReset { get; init; } = Enum.GetValues<ResetEvent>().ToDictionary(v => v, _ => new List<RegisteredAbility>());

    /// <summary>
    /// Adds an ability to this set's tracking.
    /// </summary>
    /// <param name="ability">The ability to be added.</param>
    public void AddToSet(RegisteredAbility ability)
    {
        switch (ability.AbilityType)
        {
            case AbilityType.Unknown:
                return;
            case AbilityType.Continuous:
                ContinuousAbilities.Add(ability);
                break;
            case AbilityType.Activated:
                ActivatedAbilities.Add(ability);
                break;
            case AbilityType.Triggered:
                TriggeredAbilities.Add(ability);
                break;
            case AbilityType.Immediate:
                ImmediateAbilities.Add(ability);
                break;
        }

        if (ability.ResetInformation.ResetEvent > 0)
        {
            var resetEvents = ability.GetResetEventsForAbility();
            foreach (var resetEvent in resetEvents)
            {
                AbilitiesToReset[resetEvent].Add(ability);
            }
        }
    }

    /// <summary>
    /// Resets all abilities upon a trigger event occurring.
    /// </summary>
    /// <param name="triggerEvent"></param>
    /// <returns></returns>
    public IEnumerable<RegisteredAbility> ResetAbilities(ResetEvent triggerEvent)
    {
        var resetAbilities = AbilitiesToReset[triggerEvent];
        resetAbilities.Select(ResetAbility);
        return resetAbilities;
    }

    /// <summary>
    /// Removes an ability completely from the set and from the game.
    /// </summary>
    /// <param name="ability">The ability to be reset.</param>
    /// <returns>If the ability was removed.</returns>
    public bool ResetAbility(RegisteredAbility ability)
    {
        if (ability.ResetInformation.ResetEvent > 0)
        {
            var resetEvents = ability.GetResetEventsForAbility();
            foreach (var resetEvent in resetEvents)
            {
                AbilitiesToReset[resetEvent].Remove(ability);
            }
        }

        return ability.AbilityType switch
        {
            AbilityType.Continuous => ContinuousAbilities.Remove(ability),
            AbilityType.Activated => ActivatedAbilities.Remove(ability),
            AbilityType.Triggered => TriggeredAbilities.Remove(ability),
            AbilityType.Immediate => ImmediateAbilities.Remove(ability),
            _ => false,
        };
    }
}
