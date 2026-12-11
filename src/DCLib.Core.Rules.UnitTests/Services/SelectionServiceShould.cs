
namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Rules.Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.GameplayServices.Selection;
using NSubstitute;
using Xunit;

public sealed class SelectionServiceTests
{
    private readonly IGameMessageService gameMessageService = Substitute.For<IGameMessageService>();
    private readonly SelectionService sut;

    public SelectionServiceTests()
    {
        sut = new SelectionService(gameMessageService);
    }

    [Fact]
    public async Task SelectAbilities_WhenCandidatesEqualMinimum_ReturnsAllCandidates()
    {
        var player = CreatePlayer();
        var candidates = new[] { CreateAbilityId(), CreateAbilityId() };

        var result = await sut.SelectAbilities(player, candidates, 2, 3);

        Assert.Equal(candidates, result);

        await gameMessageService.DidNotReceive().ChooseAbility(
            Arg.Any<Player>(),
            Arg.Any<IReadOnlyList<AbilityId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SelectCards_WhenCandidatesEqualMinimum_ReturnsAllCandidates()
    {
        var player = CreatePlayer();
        var candidates = new[] { CreateGameCardId(), CreateGameCardId() };

        var result = await sut.SelectCards(player, candidates, 2, 3);

        Assert.Equal(candidates, result);

        await gameMessageService.DidNotReceive().ChooseCard(
            Arg.Any<Player>(),
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SelectCharacters_WhenCandidatesEqualMinimum_ReturnsAllCandidates()
    {
        var player = CreatePlayer();
        var candidates = new[] { CreateGameCharacterId(), CreateGameCharacterId() };

        var result = await sut.SelectCharacters(player, candidates, 2, 3);

        Assert.Equal(candidates, result);

        await gameMessageService.DidNotReceive().ChooseCharacter(
            Arg.Any<Player>(),
            Arg.Any<IReadOnlyList<GameCharacterId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SelectCards_WhenCandidatesBelowMinimum_ThrowsInvalidGameOperationException()
    {
        var player = CreatePlayer();
        var candidates = new[] { CreateGameCardId() };

        await Assert.ThrowsAsync<InvalidGameOperationException>(
            () => sut.SelectCards(player, candidates, 2, 3));
    }

    [Fact]
    public async Task SelectCards_WhenCandidatesExceedMinimum_SelectsUntilMaximum()
    {
        var player = CreatePlayer();
        var candidates = new[]
        {
            CreateGameCardId(),
            CreateGameCardId(),
            CreateGameCardId()
        };

        gameMessageService.ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns(
                candidates[0],
                candidates[1],
                candidates[2]);

        var result = await sut.SelectCards(player, candidates, 1, 3);

        Assert.Equal(candidates, result);

        await gameMessageService.Received(3).ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SelectCards_WhenSelectionIsCancelled_ReturnsSelectionsMadeSoFar()
    {
        var player = CreatePlayer();
        var candidates = new[]
        {
            CreateGameCardId(),
            CreateGameCardId(),
            CreateGameCardId()
        };

        gameMessageService.ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns(candidates[0], (GameCardId?)null);

        var result = await sut.SelectCards(player, candidates, 1, 3);

        Assert.Single(result);
        Assert.Equal(candidates[0], result[0]);
    }

    [Fact]
    public async Task SelectCards_WhenSelectingAdditionalCandidates_ExcludesPreviouslySelectedCandidates()
    {
        var player = CreatePlayer();
        var candidates = new[]
        {
            CreateGameCardId(),
            CreateGameCardId(),
            CreateGameCardId()
        };

        IReadOnlyList<GameCardId>? secondCallCandidates = null;

        gameMessageService.ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var remaining = callInfo.ArgAt<IReadOnlyList<GameCardId>>(1);

                if (secondCallCandidates is null)
                {
                    secondCallCandidates = remaining;
                    return candidates[0];
                }

                return candidates[1];
            });

        await sut.SelectCards(player, candidates, 1, 2);

        Assert.NotNull(secondCallCandidates);
        Assert.Equal(3, secondCallCandidates.Count);

        var calls = gameMessageService.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(IGameMessageService.ChooseCard))
            .ToArray();

        var secondCall = calls[1].GetArguments()[1] as IReadOnlyList<GameCardId>;

        Assert.NotNull(secondCall);
        Assert.Equal(2, secondCall.Count);
        Assert.DoesNotContain(candidates[0], secondCall);
    }

    [Fact]
    public async Task SelectCards_WhenMinimumReached_AllowsCancellation()
    {
        var player = CreatePlayer();
        var candidates = new[]
        {
            CreateGameCardId(),
            CreateGameCardId(),
            CreateGameCardId()
        };

        var cancellableValues = new List<bool>();

        gameMessageService.ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var cancellable = callInfo.ArgAt<bool>(2);
                cancellableValues.Add(cancellable);

                return cancellable
                    ? (GameCardId?)null
                    : candidates[0];
            });

        await sut.SelectCards(player, candidates, 1, 3);

        Assert.Equal(new[] { false, true }, cancellableValues);
    }

    [Fact]
    public async Task SelectCards_WhenMaximumIsLowerThanCandidateCount_DoesNotExceedMaximum()
    {
        var player = CreatePlayer();
        var candidates = new[]
        {
            CreateGameCardId(),
            CreateGameCardId(),
            CreateGameCardId(),
            CreateGameCardId()
        };

        gameMessageService.ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns(candidates[0], candidates[1]);

        var result = await sut.SelectCards(player, candidates, 1, 2);

        Assert.Equal(2, result.Count);

        await gameMessageService.Received(2).ChooseCard(
            player,
            Arg.Any<IReadOnlyList<GameCardId>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    // Replace these with your project's existing test data builders.
    private static Player CreatePlayer() => new(0);
    private static AbilityId CreateAbilityId() => new();
    private static GameCardId CreateGameCardId() => new();
    private static GameCharacterId CreateGameCharacterId() => new();
}
