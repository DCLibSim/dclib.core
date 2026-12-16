namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.GameplayServices.Selection;
using NSubstitute;
using Xunit;

/// <summary>Selecting cards and characters that have to satisfy a requirement as a whole group.</summary>
public sealed class SelectionServiceGroupShould
{
    private readonly IGameMessageService gameMessageService = Substitute.For<IGameMessageService>();
    private readonly SelectionService sut;
    private readonly Player player = new(0);

    /// <summary>What the player was offered each time they were asked, and whether they could decline.</summary>
    private readonly List<(IReadOnlyList<GameCardId> Offered, bool CanDecline)> prompts = [];

    public SelectionServiceGroupShould()
    {
        sut = new SelectionService(gameMessageService);
    }

    // --- Requirements with one value per card: a level, a set ID.

    [Fact]
    public async Task DifferentLevels_PlayerIsOnlyOfferedCardsThatKeepTheLevelsDifferent()
    {
        // Requirement: 2 cards of different levels.
        var cards = Cards(4);
        var level = new Dictionary<GameCardId, int> { [cards[0]] = 3, [cards[1]] = 3, [cards[2]] = 4, [cards[3]] = 5 };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(
            player, cards, group => AllDifferent(group, card => level[card]), 2, 2);

        Assert.Equal([cards[0], cards[2]], selected);
        Assert.Equal(cards, prompts[0].Offered);
        Assert.Equal([cards[2], cards[3]], prompts[1].Offered); // The other level 3 card can't go with the first.
    }

    [Fact]
    public async Task DifferentSetIds_PlayerIsOnlyOfferedCardsWithAnotherSetId()
    {
        // Requirement: 3 cards with different set IDs, so the two copies of ST1-03 can't both be chosen.
        var cards = Cards(4);
        var setId = new Dictionary<GameCardId, string> { [cards[0]] = "ST1-03", [cards[1]] = "ST1-03", [cards[2]] = "ST1-04", [cards[3]] = "BT1-010" };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(
            player, cards, group => AllDifferent(group, card => setId[card]), 3, 3);

        // The ST1-04 and BT1-010 cards are in every valid group, so they are chosen without asking. The player only chooses between the two copies of
        // ST1-03, and picks the first.
        Assert.Equivalent(new[] { cards[0], cards[2], cards[3] }, selected);
        Assert.Single(prompts);
        Assert.Equal([cards[0], cards[1]], prompts[0].Offered);
    }

    // --- Requirements where a card can count as one of several values: colours and names.

    [Fact]
    public async Task DifferentColours_MultiColouredCardCountsAsWhicheverColourIsFree()
    {
        // Requirement: 2 cards of different colours. The Red/Blue card can go with the Red card, counting as Blue.
        var cards = Cards(3);
        var colour = new Dictionary<GameCardId, Colour> { [cards[0]] = Colour.Red | Colour.Blue, [cards[1]] = Colour.Red, [cards[2]] = Colour.Red };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(
            player, cards, group => CanAllCountAsDifferent(group, card => ColoursOf(colour[card])), 2, 2);

        // The Red/Blue card is in every valid pair, so it is chosen without asking, and the player chooses between the two Red cards.
        Assert.Equivalent(new[] { cards[0], cards[1] }, selected);
        Assert.Single(prompts);
        Assert.Equal([cards[1], cards[2]], prompts[0].Offered);
    }

    [Fact]
    public async Task DifferentColours_PlayerIsNeverAskedWhichColourACardCountsAs()
    {
        // The only valid group is all three cards, and each needs a specific colour, so nothing is asked at all.
        var cards = Cards(3);
        var colour = new Dictionary<GameCardId, Colour>
        {
            [cards[0]] = Colour.Red | Colour.Blue,
            [cards[1]] = Colour.Red,
            [cards[2]] = Colour.Blue | Colour.Green,
        };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(
            player, cards, group => CanAllCountAsDifferent(group, card => ColoursOf(colour[card])), 3, 3);

        Assert.Equal(cards, selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task DifferentColours_CardsThatCompeteForTheSameColoursAreNotAllOffered()
    {
        // Requirement: 3 cards of different colours. Red/Blue, Red/Blue and Red/Blue can't all be chosen, but any two can go with Green.
        var cards = Cards(4);
        var colour = new Dictionary<GameCardId, Colour>
        {
            [cards[0]] = Colour.Red | Colour.Blue,
            [cards[1]] = Colour.Red | Colour.Blue,
            [cards[2]] = Colour.Red | Colour.Blue,
            [cards[3]] = Colour.Green,
        };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(
            player, cards, group => CanAllCountAsDifferent(group, card => ColoursOf(colour[card])), 3, 3);

        // Green is in every valid group, so it is chosen without asking. The player then picks a Red/Blue card, and is offered only the other two
        // for the second, as the third would leave no colour for the last card.
        Assert.Contains(cards[3], selected);
        Assert.Equal(3, selected.Count);
        Assert.Equal(2, prompts.Count);
        Assert.Equal([cards[0], cards[1], cards[2]], prompts[0].Offered);
        Assert.Equal([cards[1], cards[2]], prompts[1].Offered);
    }

    [Fact]
    public async Task DifferentNames_CardWithSeveralNamesCountsAsAnyOne()
    {
        // Requirement: 2 cards with different names. Names are IDs, and the second card is named 1 and 2.
        var cards = Cards(3);
        var names = new Dictionary<GameCardId, int[]> { [cards[0]] = [1], [cards[1]] = [1, 2], [cards[2]] = [1] };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(
            player, cards, group => CanAllCountAsDifferent(group, card => names[card]), 2, 2);

        // The two-named card is in every valid pair, since a card named 1 can only go with it. The player chooses between the other two.
        Assert.Equivalent(new[] { cards[0], cards[1] }, selected);
        Assert.Single(prompts);
        Assert.Equal([cards[0], cards[2]], prompts[0].Offered);
    }

    // --- The selection itself.

    [Fact]
    public async Task Group_PlayerCanOnlyDeclineOnceTheChoicesSoFarAreAValidGroup()
    {
        // Any group of 2 or 3 containing the first card is valid, and nothing is required, so the player may choose none at all.
        var cards = Cards(3);
        var calls = 0;
        gameMessageService.ChooseCard(player, Arg.Any<IReadOnlyList<GameCardId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                prompts.Add(((IReadOnlyList<GameCardId>) call[1], (bool) call[2]));
                calls++;
                return Task.FromResult<GameCardId?>(calls switch { 1 => cards[0], 2 => cards[1], _ => null });
            });

        var selected = await sut.SelectCardGroup(player, cards, group => group.Count >= 2 && group.Contains(cards[0]), 0, 3);

        Assert.Equal([cards[0], cards[1]], selected);
        Assert.Equal([true, false, true], prompts.Select(p => p.CanDecline)); // None is allowed, one card is not a group, two is.
    }

    [Fact]
    public async Task Group_CardsThatEveryValidGroupContainAreChosenWithoutAsking()
    {
        var cards = Cards(3);

        var selected = await sut.SelectCardGroup(player, cards, group => group.Contains(cards[0]) && group.Contains(cards[2]), 2, 2);

        Assert.Equal([cards[0], cards[2]], selected);
        await gameMessageService.DidNotReceiveWithAnyArgs().ChooseCard(default, default!, default, default);
    }

    [Fact]
    public async Task Group_WhenNoGroupIsValid_Throws()
    {
        var cards = Cards(3);

        await Assert.ThrowsAsync<InvalidGameOperationException>(() => sut.SelectCardGroup(player, cards, _ => false, 1, 2));
    }

    [Fact]
    public async Task Group_WhenNoGroupIsValidAndNoneIsAllowed_ReturnsNothing()
    {
        var cards = Cards(3);

        var selected = await sut.SelectCardGroup(player, cards, _ => false, 0, 2);

        Assert.Empty(selected);
    }

    [Fact]
    public async Task Group_WhenThereAreFewerCandidatesThanTheMinimum_Throws()
    {
        await Assert.ThrowsAsync<InvalidGameOperationException>(() => sut.SelectCardGroup(player, Cards(1), _ => true, 2, 2));
    }

    [Fact]
    public async Task Group_IsCheckedOncePerCombinationOfEachAllowedSize_BeforeThePlayerIsAsked()
    {
        var cards = Cards(5);
        var checkedSizes = new List<int>();
        var askedBeforeChecksFinished = false;
        gameMessageService.ChooseCard(player, Arg.Any<IReadOnlyList<GameCardId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                askedBeforeChecksFinished = checkedSizes.Count != 10 + 10;
                return Task.FromResult<GameCardId?>(((IReadOnlyList<GameCardId>) call[1])[0]);
            });

        await sut.SelectCardGroup(player, cards, group => { checkedSizes.Add(group.Count); return true; }, 2, 3);

        Assert.Equal(10, checkedSizes.Count(size => size == 2)); // C(5, 2)
        Assert.Equal(10, checkedSizes.Count(size => size == 3)); // C(5, 3)
        Assert.False(askedBeforeChecksFinished);
    }

    [Fact]
    public async Task CharacterGroup_ChoosesLikeCardGroup()
    {
        // Requirement: 2 characters of different levels.
        var characters = new[] { new GameCharacterId(Guid.NewGuid()), new GameCharacterId(Guid.NewGuid()), new GameCharacterId(Guid.NewGuid()) };
        var level = new Dictionary<GameCharacterId, int> { [characters[0]] = 4, [characters[1]] = 4, [characters[2]] = 5 };
        var offers = new List<IReadOnlyList<GameCharacterId>>();
        gameMessageService.ChooseCharacter(player, Arg.Any<IReadOnlyList<GameCharacterId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                offers.Add((IReadOnlyList<GameCharacterId>) call[1]);
                return Task.FromResult<GameCharacterId?>(((IReadOnlyList<GameCharacterId>) call[1])[0]);
            });

        var selected = await sut.SelectCharacterGroup(
            player, characters, group => AllDifferent(group, character => level[character]), 2, 2);

        // The level 5 character is in every valid pair, so it is chosen without asking, and the player chooses between the two level 4 characters.
        Assert.Equivalent(new[] { characters[0], characters[2] }, selected);
        Assert.Equal([characters[0], characters[1]], Assert.Single(offers));
    }

    // The group checks below stand in for what a script passes in.

    /// <summary>A requirement where each card has one value, such as a level or a set ID: no two may match.</summary>
    private static bool AllDifferent<T, TValue>(IReadOnlyList<T> group, Func<T, TValue> valueOf) =>
        group.Select(valueOf).Distinct().Count() == group.Count;

    /// <summary>A requirement where a card counts as any one of several values, such as colours or names: each card has to be able to count as a different one.</summary>
    private static bool CanAllCountAsDifferent<T, TValue>(IReadOnlyList<T> group, Func<T, IEnumerable<TValue>> valuesOf)
        where TValue : notnull
    {
        var options = group.Select(item => valuesOf(item).ToArray()).ToArray();
        var used = new HashSet<TValue>();
        return Assign(0);

        bool Assign(int index) =>
            index == options.Length || options[index].Any(value => used.Add(value) && (Assign(index + 1) || !used.Remove(value)));
    }

    private static IEnumerable<Colour> ColoursOf(Colour colours) =>
        Enum.GetValues<Colour>().Where(colour => colour != Colour.None && colours.HasFlag(colour));

    private static GameCardId[] Cards(int count) => Enumerable.Range(0, count).Select(_ => new GameCardId(Guid.NewGuid())).ToArray();

    private void PlayerPicksFirstOffered() =>
        gameMessageService.ChooseCard(player, Arg.Any<IReadOnlyList<GameCardId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var offered = (IReadOnlyList<GameCardId>) call[1];
                prompts.Add((offered, (bool) call[2]));
                return Task.FromResult<GameCardId?>(offered[0]);
            });
}
