namespace DCLib.Core.Game.Models;

using System.Collections.ObjectModel;
using DCLib.Core.Data.Types;

/// <summary>
/// A stack-like structure that keeps track of abilities that triggered with the same priority.
/// </summary>
internal sealed class AbilityStack// : IEnumerable<ReadOnlyDictionary<Player, IList<Ability>>>
{
    /// <summary>
    /// The main ability stack that is being tracked.
    /// </summary>
    private readonly List<ReadOnlyDictionary<Player, IList<Ability>>> abilityStack = [];

    /// <summary>
    /// A list of abilities waiting to be triggered by <see cref="TriggerPendingAbilities"/>.
    /// </summary>
    private readonly List<Ability> pendingTriggerAbilities = [];

    public int Count => abilityStack.Count;

    /// <summary>
    /// Adds abilities to be triggered the next time <see cref="TriggerPendingAbilities"/> is called.
    /// </summary>
    /// <param name="abilities">A list of abilities that got triggered.</param>
    public void AddToPendingTrigger(IEnumerable<Ability> abilities)
    {
        pendingTriggerAbilities.AddRange(abilities);
    }

    /// <summary>
    /// Removes an ability from the ability stack.
    /// </summary>
    /// <param name="ability">The ability to remove from the stack.</param>
    /// <returns>If the ability was successfully removed from the stack.</returns>
    /// <remarks>
    /// An ability should never be passed in that can't be removed. However, to allow the consumer to control
    /// the interaction, it is left to the consumer to throw the exception.
    /// </remarks>
    public bool RemoveAbility(Ability ability)
    {
        if (abilityStack.Count == 0)
        {
            return false;
        }

        var highestPriority = abilityStack.Last();
        highestPriority.TryGetValue(ability.GetHandlerPlayer(), out var abilities);

        // Failed to remove the ability, so the ability wasn't removed.
        if (abilities?.Remove(ability) != true)
        {
            return false;
        }

        // Clear our the trigger group from the stack.
        if (highestPriority.All(kv => kv.Value.Count == 0))
        {
            abilityStack.Remove(highestPriority);
        }

        return true;
    }

    /// <summary>
    /// Adds all abilities pending trigger to the stack.
    /// </summary>
    public void TriggerPendingAbilities()
    {
        if (pendingTriggerAbilities.Count == 0)
        {
            return;
        }

        var triggeredAbilities = pendingTriggerAbilities
            .GroupBy(ab => ab.GetHandlerPlayer())
            .ToDictionary<IGrouping<Player, Ability>, Player, IList<Ability>>(kv => kv.Key, kv => kv.ToList())
            .AsReadOnly();
        abilityStack.Add(triggeredAbilities);
    }

    // public ReadOnlyDictionary<Player, IList<Ability>> this[int index] { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    // public IEnumerator<ReadOnlyDictionary<Player, IList<Ability>>> GetEnumerator()
    // {
    //     return abilityStack.GetEnumerator();
    // }

    // IEnumerator IEnumerable.GetEnumerator()
    // {
    //     return GetEnumerator();
    // }

}