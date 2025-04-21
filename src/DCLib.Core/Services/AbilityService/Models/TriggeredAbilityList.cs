namespace DCLib.Core.Services.AbilityService.Models;

using System.Collections;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;

/// <summary>
/// A list of abilities, used for sorting triggered abilities.
/// It automatically sorts all items in the list by their <see cref="Ability.Event"/>.
/// </summary>
internal sealed class TriggeredAbilityList : IList<Ability>
{
    private List<Ability> abilities = [];

    public Ability this[int index]
    {
        get => abilities[index];
        set
        {
            RemoveAt(index);
            Add(value);
        }
    }

    public int Count => throw new NotImplementedException();

    public bool IsReadOnly => throw new NotImplementedException();

    public void Add(Ability item)
    {
        (var startIndex, var length) = GetEventRange(item.Event);

        // Add as last item in the range.
        abilities.Insert(startIndex + length - 1, item);
    }

    public void Clear()
    {
        abilities.Clear();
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

    public int IndexOf(Ability item)
    {
        return abilities.IndexOf(item);
    }

    /// <inheritdoc cref="IList.Insert(int, object?)"/>
    /// <param name="index">The zero-based index at which the value should be inserted from the first matching event.</param>
    /// <param name="item">The item to be inserted.</param>
    public void Insert(int index, Ability item)
    {
        (var startIndex, var length) = GetEventRange(item.Event);
        if (index >= length)
        {
            // Add as last item in the range.
            abilities.Insert(startIndex + length - 1, item);
        }

        abilities.Insert(startIndex + index, item);
    }

    public bool Remove(Ability item)
    {
        return abilities.Remove(item);
    }

    public void RemoveAt(int index)
    {
        abilities.RemoveAt(index);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    /// Gets a range where all of the items are of the specified trigger event.
    /// </summary>
    /// <param name="trigger">The trigger event to retrieve.</param>
    /// <returns>The first index that has the trigger event, and the number of items with the trigger event.</returns>
    public (int StartIndex, int Length) GetEventRange(TriggerEvent trigger)
    {
        // Ensure the abilities list is sorted by the trigger for binary search
        if (abilities.Count == 0)
        {
            return (-1, 0); // Return (-1, 0) if the list is empty
        }

        var firstIndex = FindFirstEventIndex(trigger);

        // If no matching event is found, return (-1, 0)
        if (firstIndex == -1)
        {
            return (-1, 0);
        }

        var lastIndex = FindLastIndex(trigger, firstIndex);

        // Calculate the length of the range
        var length = lastIndex - firstIndex + 1;

        return (firstIndex, length);
    }

    /// <summary>
    /// Finds the index of the first index of an ability with the triggered event.
    /// </summary>
    /// <param name="trigger">The event to search for.</param>
    /// <param name="low">The index to start searching from.</param>
    /// <param name="high">The index to stop searching at.</param>
    /// <returns>The index of the first item with the specified trigger event, or a -1 if no item was found.</returns>
    internal int FindFirstEventIndex(TriggerEvent trigger, int low = 0, int? high = null)
    {
        // Perform a binary search to find the first item with the specific trigger event.
        var tHigh = high ?? (abilities.Count - 1);
        while (low <= tHigh)
        {
            var mid = (low + tHigh) / 2;
            var compareToResult = abilities[mid].Event.CompareTo(trigger);
            if (compareToResult < 0)
            {
                // Narrow towards the right half
                low = mid + 1;
            }
            else
            {
                // Narrow to the left half
                tHigh = mid - 1;
            }
        }

        // Validate the found index, if an invalid index return a bad index.
        if (low >= abilities.Count || abilities[low].Event != trigger)
        {
            return -1;
        }

        // Return the found index
        return low;
    }

    /// <summary>
    /// Finds the index of the last index of an ability with the triggered event.
    /// </summary>
    /// <param name="trigger">The event to search for.</param>
    /// <param name="low">The index to stop searching at.</param>
    /// <param name="high">The index to start searching from.</param>
    /// <returns>The index of the last item with the specified trigger event, or a -1 if no item was found.</returns>
    internal int FindLastIndex(TriggerEvent trigger, int low = 0, int? high = null)
    {
        // Set the upper boundary for the binary search
        var tHigh = high ?? (abilities.Count - 1);

        // Perform binary search
        while (low <= tHigh)
        {
            var mid = (low + tHigh) / 2;
            var compareToResult = abilities[mid].Event.CompareTo(trigger);

            if (compareToResult > 0)
            {
                // Narrow towards the left half
                tHigh = mid - 1;
            }
            else
            {
                // Narrow towards the right half (or keep looking for the last occurrence)
                low = mid + 1;
            }
        }

        // Validate the found index
        if (tHigh < 0 || !abilities[tHigh].Event.Equals(trigger))
        {
            return -1;
        }

        // Return the found index
        return tHigh;
    }
}