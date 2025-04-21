namespace DCLib.Core.Services.AbilityService.Models;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;

/// <summary>
/// A list of all registered abilities to retrieve from.
/// </summary>
internal sealed class AbilitySet
{
    /// <summary>
    /// A list of continuous abilities to track each time an event occurs.
    /// </summary>
    public List<Ability> ContinuousAbilities { get; init; } = [];

    /// <summary>
    /// A list of activated abilities to track during the main phase.
    /// </summary>
    public List<Ability> ActivatedAbilities { get; init; } = [];

    /// <summary>
    /// A list of triggered non-immediate abilities to retrieve from, when an event is called.
    /// </summary>
    public TriggeredAbilityList TriggeredAbilities { get; init; } = [];

    /// <summary>
    /// A list of immediate abilities to retrieve from, when an event is called.
    /// </summary>
    public TriggeredAbilityList ImmediateAbilities { get; init; } = [];

    public Dictionary<TriggerEvent, Ability> AbilitiesToReset { get; init; } = [];

    public void AddToSet(Ability ability)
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

        if (ability.ResetEvent > 0)
        {
            var resetEvents = ability.GetResetEventsForAbility();
            foreach (var resetEvent in resetEvents)
            {
                AbilitiesToReset.Add(resetEvent, ability);
            }
        }
    }

    public bool ResetAbility(Ability ability)
    {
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
