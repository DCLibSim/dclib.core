namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data.Types;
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

    // --- When the requirement can't be met, nothing is chosen and the player is not asked.

    [Fact]
    public async Task DifferentLevels_WhenTheCardsAllShareALevel_ReturnsNothingWithoutAsking()
    {
        var cards = Cards(3);
        var level = cards.ToDictionary(card => card, _ => 4);
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => AllDifferent(group, card => level[card]), 2, 3);

        Assert.Empty(selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task DifferentSetIds_WhenThereAreTooFewSetIds_ReturnsNothingWithoutAsking()
    {
        // Requirement: 3 cards with different set IDs, but the cards only have two between them.
        var cards = Cards(4);
        var setId = new Dictionary<GameCardId, string> { [cards[0]] = "ST1-03", [cards[1]] = "ST1-03", [cards[2]] = "ST1-04", [cards[3]] = "ST1-04" };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => AllDifferent(group, card => setId[card]), 3, 3);

        Assert.Empty(selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task DifferentColours_WhenMultiColouredCardsCompeteForTooFewColours_ReturnsNothingWithoutAsking()
    {
        // Requirement: 3 cards of different colours. Every card is Red/Blue, so only two colours are available however they are counted.
        var cards = Cards(3);
        var colour = cards.ToDictionary(card => card, _ => Colour.Red | Colour.Blue);
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => CanAllCountAsDifferent(group, card => ColoursOf(colour[card])), 3, 3);

        Assert.Empty(selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task DifferentNames_WhenCardsCanOnlyCountAsTheSameName_ReturnsNothingWithoutAsking()
    {
        // Requirement: 2 cards with different names. One card is named 1 and the other is named 1 as well, so neither can count as another name.
        var cards = Cards(2);
        var names = new Dictionary<GameCardId, int[]> { [cards[0]] = [1], [cards[1]] = [1] };
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => CanAllCountAsDifferent(group, card => names[card]), 2, 2);

        Assert.Empty(selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task DifferentNames_WhenCardsWithSeveralNamesShareAllOfThem_ReturnsNothingWithoutAsking()
    {
        // Requirement: 3 cards with different names. Three cards named 1 and 2 only have two names between them.
        var cards = Cards(3);
        var names = cards.ToDictionary(card => card, _ => new[] { 1, 2 });
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => CanAllCountAsDifferent(group, card => names[card]), 3, 3);

        Assert.Empty(selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task Group_WhenThePlayerDeclinesBeforeTheChoicesAreAValidGroup_ReturnsNothing()
    {
        // The player can't decline here, but if the answer is none anyway, a part of a group is not returned as if it were a group.
        var cards = Cards(3);
        gameMessageService.ChooseCard(player, Arg.Any<IReadOnlyList<GameCardId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                prompts.Add(((IReadOnlyList<GameCardId>) call[1], (bool) call[2]));
                return Task.FromResult<GameCardId?>(prompts.Count == 1 ? cards[0] : null);
            });

        var selected = await sut.SelectCardGroup(player, cards, group => group.Count == 2, 2, 2);

        Assert.Empty(selected);
        Assert.False(prompts[^1].CanDecline);
    }

    [Fact]
    public async Task Group_WhenThePlayerChoosesACardThatWasNotOffered_ReturnsNothing()
    {
        // Requirement: 2 cards of different levels. The player answers with the card of the same level as their first choice.
        var cards = Cards(4);
        var level = new Dictionary<GameCardId, int> { [cards[0]] = 3, [cards[1]] = 3, [cards[2]] = 4, [cards[3]] = 4 };
        gameMessageService.ChooseCard(player, Arg.Any<IReadOnlyList<GameCardId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                prompts.Add(((IReadOnlyList<GameCardId>) call[1], (bool) call[2]));
                return Task.FromResult<GameCardId?>(prompts.Count == 1 ? cards[0] : cards[1]);
            });

        var selected = await sut.SelectCardGroup(player, cards, group => AllDifferent(group, card => level[card]), 2, 2);

        Assert.Empty(selected);
        Assert.Equal([cards[2], cards[3]], prompts[1].Offered); // The second answer was not one of these.
    }

    // --- Different colours, different levels and different names, all at once, with cards that have several colours or names.

    [Fact]
    public async Task AllDifferent_CardsWithSeveralColoursAndNamesAreAllChosenWhenEachCanCountAsSomethingDifferent()
    {
        // Requirement: 3 cards with different levels, different colours and different names.
        // The first card is Red/Blue and named 1 or 2, the second is Red and named 1, and the third is Blue/Green and named 2 or 3.
        // The only way is Blue, Red and Green, and names 2, 1 and 3, and it is the only group, so nothing is asked.
        var (cards, data) = Describe(
            new TestCard(3, Colour.Red | Colour.Blue, [1, 2]),
            new TestCard(4, Colour.Red, [1]),
            new TestCard(5, Colour.Blue | Colour.Green, [2, 3]));
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => AreAllDifferent(group, data), 3, 3);

        Assert.Equal(cards, selected);
        Assert.Empty(prompts);
    }

    [Fact]
    public async Task AllDifferent_PlayerIsOnlyOfferedCardsThatCanStillFormAGroup()
    {
        // Requirement: 3 cards with different levels, colours and names.
        // The second and third cards are in every group. The first and fourth are both level 3, so the player chooses one of them.
        var (cards, data) = Describe(
            new TestCard(3, Colour.Red | Colour.Blue, [1, 2]),
            new TestCard(4, Colour.Red, [1]),
            new TestCard(5, Colour.Blue | Colour.Green, [2, 3]),
            new TestCard(3, Colour.Green, [4]));
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => AreAllDifferent(group, data), 3, 3);

        Assert.Equivalent(new[] { cards[0], cards[1], cards[2] }, selected);
        Assert.Single(prompts);
        Assert.Equal([cards[0], cards[3]], prompts[0].Offered);
    }

    [Theory]
    [InlineData("level")]
    [InlineData("colour")]
    [InlineData("name")]
    public async Task AllDifferent_WhenOnlyOneOfTheThreeRequirementsFails_ReturnsNothingWithoutAsking(string failing)
    {
        // Requirement: 2 cards with different levels, colours and names. The cards clash in the one named, and are different in the other two,
        // even though they have several colours and names to count as.
        var (cards, data) = Describe(
            new TestCard(failing == "level" ? 3 : 4, failing == "colour" ? Colour.Red : Colour.Red | Colour.Blue, failing == "name" ? [1] : [1, 2]),
            new TestCard(failing == "level" ? 3 : 5, failing == "colour" ? Colour.Red : Colour.Blue | Colour.Green, failing == "name" ? [1] : [2, 3]));
        PlayerPicksFirstOffered();

        var selected = await sut.SelectCardGroup(player, cards, group => AreAllDifferent(group, data), 2, 2);

        Assert.Empty(selected);
        Assert.Empty(prompts);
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
    public async Task Group_WhenNoGroupIsValid_ReturnsNothingWithoutAsking()
    {
        var cards = Cards(3);

        var selected = await sut.SelectCardGroup(player, cards, _ => false, 1, 2);

        Assert.Empty(selected);
        await gameMessageService.DidNotReceiveWithAnyArgs().ChooseCard(default, default!, default, default);
    }

    [Fact]
    public async Task Group_WhenNoGroupIsValidAndNoneIsAllowed_ReturnsNothing()
    {
        var cards = Cards(3);

        var selected = await sut.SelectCardGroup(player, cards, _ => false, 0, 2);

        Assert.Empty(selected);
    }

    [Fact]
    public async Task Group_WhenThereAreFewerCandidatesThanTheMinimum_ReturnsNothingWithoutAsking()
    {
        var selected = await sut.SelectCardGroup(player, Cards(1), _ => true, 2, 2);

        Assert.Empty(selected);
        await gameMessageService.DidNotReceiveWithAnyArgs().ChooseCard(default, default!, default, default);
    }

    [Fact]
    public async Task Group_IsOnlyCheckedForAllowedSizes_AndNeverForTheSameGroupTwice()
    {
        var cards = Cards(5);
        var checkedGroups = new List<IReadOnlyList<GameCardId>>();
        PlayerPicksFirstOffered();

        await sut.SelectCardGroup(
            player,
            cards,
            group =>
            {
                checkedGroups.Add(group);
                return group.Count == 3;
            },
            2,
            3);

        Assert.All(checkedGroups, group => Assert.InRange(group.Count, 2, 3));
        Assert.Equal(checkedGroups.Count, checkedGroups.Select(group => string.Join(',', group)).Distinct().Count());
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

    /// <summary>The requirement all three at once: different levels, and each card able to count as a different colour and as a different name.</summary>
    private static bool AreAllDifferent(IReadOnlyList<GameCardId> group, Dictionary<GameCardId, TestCard> data) =>
        AllDifferent(group, card => data[card].Level)
        && CanAllCountAsDifferent(group, card => ColoursOf(data[card].Colours))
        && CanAllCountAsDifferent(group, card => data[card].Names);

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

    private static GameCardId[] Cards(int count) => Enumerable.Range(0, count).Select(_ => new GameCardId(Guid.NewGuid())).ToArray();

    private static IEnumerable<Colour> ColoursOf(Colour colours) =>
        Enum.GetValues<Colour>().Where(colour => colour != Colour.None && colours.HasFlag(colour));

    private static (GameCardId[] Cards, Dictionary<GameCardId, TestCard> Data) Describe(params TestCard[] described)
    {
        var cards = Cards(described.Length);
        return (cards, cards.Zip(described).ToDictionary(pair => pair.First, pair => pair.Second));
    }

    private void PlayerPicksFirstOffered() =>
        gameMessageService.ChooseCard(player, Arg.Any<IReadOnlyList<GameCardId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var offered = (IReadOnlyList<GameCardId>) call[1];
                prompts.Add((offered, (bool) call[2]));
                return Task.FromResult<GameCardId?>(offered[0]);
            });

    /// <summary>What a card is, as far as the group requirements go.</summary>
    private sealed record TestCard(int Level, Colour Colours, int[] Names);
}
