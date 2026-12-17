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
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<GameCharacterId>> SelectCharacterGroup(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        Func<IReadOnlyList<GameCharacterId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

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
}
