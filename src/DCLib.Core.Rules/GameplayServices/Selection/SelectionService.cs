namespace DCLib.Core.Rules.GameplayServices.Selection;

using Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Types;

/// <inheritdoc />
internal sealed class SelectionService : ISelectionService
{
    private readonly IGameMessageService gameMessageService;

    public SelectionService(IGameMessageService gameMessageService)
    {
        this.gameMessageService = gameMessageService;
    }

    public Task<IReadOnlyList<AbilityId>> SelectAbilities(Player player, IReadOnlyList<AbilityId> from, int min, int max, CancellationToken cancellationToken = default)
    {
        return Select(from, min, max, (remaining, cancellable) => 
            gameMessageService.ChooseAbility(player, remaining, cancellable, cancellationToken));
    }
        

    public Task<IReadOnlyList<GameCardId>> SelectCards(Player player, IReadOnlyList<GameCardId> from, int min, int max, CancellationToken cancellationToken = default)
    {
        return Select(from, min, max, (remaining, cancellable) => 
            gameMessageService.ChooseCard(player, remaining, cancellable, cancellationToken));
    }

    public Task<IReadOnlyList<GameCharacterId>> SelectCharacters(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        int min,
        int max,
        CancellationToken cancellationToken = default)
    {
        return Select(from, min, max, (remaining, cancellable) =>
            gameMessageService.ChooseCharacter(player, remaining, cancellable, cancellationToken));
    }

    public Task<IReadOnlyList<GameCardId>> SelectCardGroup(
        Player player,
        IReadOnlyList<GameCardId> from,
        Func<IReadOnlyList<GameCardId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default)
    {
        return SelectGroup(from, groupCheck, min, max, (remaining, cancellable) =>
            gameMessageService.ChooseCard(player, remaining, cancellable, cancellationToken));
    }

    public Task<IReadOnlyList<GameCharacterId>> SelectCharacterGroup(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        Func<IReadOnlyList<GameCharacterId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default)
    {
        return SelectGroup(from, groupCheck, min, max, (remaining, cancellable) =>
            gameMessageService.ChooseCharacter(player, remaining, cancellable, cancellationToken));
    }

    private static async Task<IReadOnlyList<T>> Select<T>(IReadOnlyList<T> candidates, int min, int max, Func<IReadOnlyList<T>, bool, Task<T?>> choose)
        where T : struct
    {
        if (candidates.Count < min)
        {
            throw new InvalidGameOperationException($"Not enough to select. Minimum required: {min}, available: {candidates.Count}");
        }

        if (candidates.Count == min)
        {
            return candidates;
        }

        var selected = new List<T>();
        for (var i = 0; i < Math.Min(max, candidates.Count); i++)
        {
            var chosen = await choose(candidates.Except(selected).ToList(), i >= min);
            if (chosen is null)
            {
                break;
            }

            selected.Add(chosen.Value);
        }

        return selected.AsReadOnly();
    }

    /// <summary>
    /// Selects a group one choice at a time. A candidate is only offered if the choices so far plus that candidate can still be completed into a
    /// group that satisfies the check, so the player can never be left with a selection that cannot be finished.
    /// </summary>
    private static async Task<IReadOnlyList<T>> SelectGroup<T>(
        IReadOnlyList<T> candidates,
        Func<IReadOnlyList<T>, bool> groupCheck,
        int min,
        int max,
        Func<IReadOnlyList<T>, bool, Task<T?>> choose)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(groupCheck);

        max = Math.Min(max, candidates.Count);

        // The same group comes up for many candidates, and the check can be a script callback, so each group is only checked once.
        var checkResults = new Dictionary<string, bool>();

        var selected = new List<int>();
        while (true)
        {
            // The choices so far can be left as they are if they are a valid group (or nothing at all, when that is allowed).
            var canStop = selected.Count == 0
                ? min == 0
                : selected.Count >= min && IsValidGroup(selected);

            var offered = selected.Count == max
                ? []
                : Enumerable.Range(0, candidates.Count)
                    .Where(index => !selected.Contains(index) && CanBecomeValid([..selected, index], 0, -1))
                    .ToList();

            // Nothing can be added: either there never was a valid group, or the choices so far are one. The player is only asked while a
            // valid group is still possible, so having started selecting means there was one.
            if (offered.Count == 0)
            {
                break;
            }

            // Like selecting exactly the minimum, choices with no alternative are made without asking: when the selection cannot stop yet, a
            // candidate that no valid group can do without has to be part of it.
            if (!canStop)
            {
                var required = offered.Count == 1
                    ? offered
                    : offered.Where(index => !CanBecomeValid([..selected], 0, index)).ToList();
                if (required.Count > 0)
                {
                    selected.AddRange(required);
                    continue;
                }
            }

            var chosen = await choose(offered.Select(index => candidates[index]).ToList(), canStop);
            var chosenIndex = chosen is null
                ? -1
                : offered.FindIndex(index => EqualityComparer<T>.Default.Equals(candidates[index], chosen.Value));
            if (chosenIndex < 0)
            {
                break;
            }

            selected.Add(offered[chosenIndex]);
        }

        // Whatever ended the selection, only a group that satisfies the check is returned.
        return selected.Count >= min && selected.Count > 0 && IsValidGroup(selected)
            ? selected.Select(index => candidates[index]).ToList().AsReadOnly()
            : [];

        // Whether the group is, or can be added to (with candidates other than the excluded one) until it is, a valid group. Stops at the first.
        bool CanBecomeValid(List<int> group, int from, int excluded)
        {
            if (group.Count >= min && IsValidGroup(group))
            {
                return true;
            }

            if (group.Count == max)
            {
                return false;
            }

            for (var index = from; index < candidates.Count; index++)
            {
                if (index == excluded || group.Contains(index))
                {
                    continue;
                }

                group.Add(index);
                var found = CanBecomeValid(group, index + 1, excluded);
                group.RemoveAt(group.Count - 1);
                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        bool IsValidGroup(List<int> group)
        {
            var ordered = group.Order().ToList();
            var key = string.Join(',', ordered);
            if (checkResults.TryGetValue(key, out var result))
            {
                return result;
            }

            result = groupCheck(ordered.Select(index => candidates[index]).ToList().AsReadOnly());
            checkResults[key] = result;

            return result;
        }
    }
}
