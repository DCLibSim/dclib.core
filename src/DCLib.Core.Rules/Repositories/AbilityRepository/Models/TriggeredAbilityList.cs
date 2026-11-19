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
        // Don't add the ability if it does not have a trigger event.
        // As it won't ever be usable.
        if (ability.Event == TriggerEvent.None)
        {
            return;
        }

        // An event is one id, so an ability is listed under exactly one event. A value that is not an event (for example two built-in
        // events combined the old flag way) would be listed under an id that nothing raises, so it is refused instead.
        if (!IsEvent(ability.Event))
        {
            throw new ArgumentOutOfRangeException(
                nameof(ability),
                ability.Event,
                $"Trigger event {(uint) ability.Event} is not a built-in event, and is below the custom events that start at {(uint) TriggerEvent.Custom}. " +
                "An ability has exactly one trigger event, so register it once for each event instead of combining events.");
        }

        abilities.Add(ability);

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

    private static bool IsEvent(TriggerEvent triggerEvent) => triggerEvent >= TriggerEvent.Custom || Enum.IsDefined(triggerEvent);
}