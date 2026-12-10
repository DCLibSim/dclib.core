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
        abilitiesByEvent = new();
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
        abilities.Add(ability);
        
        // Don't add the ability if it does not have a trigger event, as it will never trigger.
        // However, we want to add it to the full ability list so that abilities that can't activate normally have somewhere to go.
        if (ability.Event == TriggerEvent.None)
        {
            return;
        }

        if (!abilitiesByEvent.TryGetValue(ability.Event, out var list))
        {
            list = [];
            abilitiesByEvent[ability.Event] = list;
        }

        list.Add(ability);
    }

    private bool RemoveFromList(RegisteredAbility ability)
    {
        var result = abilities.Remove(ability);

        // An ability with no event, or one that was never added, has no list to leave.
        if (ability.Event != TriggerEvent.None && abilitiesByEvent.TryGetValue(ability.Event, out var list))
        {
            result |= list.Remove(ability);
        }

        return result;
    }
}