namespace DCLib.Core.Repositories.AbilityRepository.Models;

using System.Collections;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Game.Models;

/// <summary>
/// A list of abilities, used for sorting triggered abilities.
/// It automatically sorts all items in the list by their <see cref="Ability.Event"/>.
/// </summary>
internal sealed class TriggeredAbilityList : ICollection<Ability>
{
    private HashSet<Ability> abilities;

    private Dictionary<TriggerEvent, List<Ability>> abilitiesByEvent;

    public TriggeredAbilityList()
    {
        abilities = new();
        abilitiesByEvent = Enum.GetValues<TriggerEvent>().ToDictionary(v => v, _ => new List<Ability>());
    }

    public int Count => abilities.Count;

    public bool IsReadOnly => false;

    public IEnumerable<Ability> this[TriggerEvent triggerEvent] => abilitiesByEvent[triggerEvent];

    public void Add(Ability item)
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

    public bool Contains(Ability item)
    {
        return abilities.Contains(item);
    }

    public void CopyTo(Ability[] array, int arrayIndex)
    {
        abilities.CopyTo(array, arrayIndex);
    }

    public IEnumerator<Ability> GetEnumerator()
    {
        return abilities.GetEnumerator();
    }

    public bool Remove(Ability item)
    {
        return RemoveFromList(item);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private void AddToList(Ability ability)
    {
        // Don't add the ability if it does not have a trigger event.
        // As it won't ever be usable.
        if (ability.Event == TriggerEvent.None)
        {
            return;
        }

        abilities.Add(ability);

        var triggerEvents = ability.GetEventsForAbility();
        foreach (var triggerEvent in triggerEvents)
        {
            abilitiesByEvent[triggerEvent].Add(ability);
        }
    }

    private bool RemoveFromList(Ability ability)
    {
        // No events to loop over, so simply attempt to remove it from the list.
        if (ability.Event == TriggerEvent.None)
        {
            return abilities.Remove(ability);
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