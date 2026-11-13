namespace DCLib.Core.Rules.Repositories.AbilityRepository.Models;

using System.Collections;
using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Models;

/// <summary>
/// A list of registered abilities, used for sorting triggered abilities.
/// It automatically sorts all items in the list by their <see cref="Ability.Event"/>.
/// </summary>
internal sealed class TriggeredAbilityList : ICollection<RegisteredAbility>
{
    private readonly HashSet<RegisteredAbility> abilities;

    private readonly Dictionary<TriggerEvent, List<RegisteredAbility>> abilitiesByEvent;

    public TriggeredAbilityList()
    {
        abilities = new();
        abilitiesByEvent = Enum.GetValues<TriggerEvent>().ToDictionary(v => v, _ => new List<RegisteredAbility>());
    }

    public int Count => abilities.Count;

    public bool IsReadOnly => false;

    public IEnumerable<RegisteredAbility> this[TriggerEvent triggerEvent] => abilitiesByEvent.GetValueOrDefault(triggerEvent, []);

    public void Add(RegisteredAbility item)
    {
        AddToList(item);
    }

    public void Clear()
    {
        abilities.Clear();
        
        foreach (var list in abilitiesByEvent)
        {
            list.Value.Clear();
        }
    }

    public bool Contains(RegisteredAbility item)
    {
        return abilities.Contains(item);
    }

    public void CopyTo(RegisteredAbility[] array, int arrayIndex)
    {
        abilities.CopyTo(array, arrayIndex);
    }

    public IEnumerator<RegisteredAbility> GetEnumerator()
    {
        return abilities.GetEnumerator();
    }

    public bool Remove(RegisteredAbility item)
    {
        return RemoveFromList(item);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private void AddToList(RegisteredAbility ability)
    {
        switch (ability.Event)
        {
            // Don't add the ability if it does not have a trigger event.
            // As it won't ever be usable.
            case TriggerEvent.None:
                return;
            case >= TriggerEvent.Custom:
                {
                    // Add to full list
                    abilities.Add(ability);
                    
                    // Add to event map
                    if (abilitiesByEvent.TryGetValue(ability.Event, out var list))
                    {
                        list.Add(ability);
                    }
                    else
                    {
                        abilitiesByEvent[ability.Event] = [ability];
                    }

                    return;
                }
        }

        abilities.Add(ability);

        var triggerEvents = ability.GetEventsForAbility();
        foreach (var triggerEvent in triggerEvents)
        {
            abilitiesByEvent[triggerEvent].Add(ability);
        }
    }

    private bool RemoveFromList(RegisteredAbility ability)
    {
        switch (ability.Event)
        {
            // No events to loop over, so simply attempt to remove it from the list.
            case TriggerEvent.None:
                return abilities.Remove(ability);
            case >= TriggerEvent.Custom:
                {
                    var removedFromEvents = abilitiesByEvent.TryGetValue(ability.Event, out var list) && list.Remove(ability);
                    var removedFromAll = abilities.Remove(ability);
                    return removedFromAll || removedFromEvents;
                }
        }

        var result = abilities.Remove(ability);

        var triggerEvents = ability.GetEventsForAbility();
        foreach (var triggerEvent in triggerEvents)
        {
            result |= abilitiesByEvent[triggerEvent].Remove(ability);
        }

        return result;
    }
}