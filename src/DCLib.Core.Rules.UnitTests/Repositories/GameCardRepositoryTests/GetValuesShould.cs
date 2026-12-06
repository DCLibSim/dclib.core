namespace DCLib.Core.Rules.UnitTests.Repositories.GameCardRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using Rules.Repositories.GameCardRepository;

public sealed class GetValuesShould
{
    [Fact]
    public void ReturnOnlyExistingCards()
    {
        var repo = new GameCardRepository();
        var card1 = new Card
        {
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Black,
            CardName = 1,
            PlayCost = 10,
            Dp = 1000,
            SetId = "T-001",
        };
        var card2 = new Card
        {
            CardType = CardTypes.Option,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-002",
        };
        var owner = new Player();

        var added1 = repo.Add(card1, owner);
        _ = repo.Add(card2, owner);

        var result = repo.GetValues(added1.GlobalId, new GameCardId()).ToList();

        Assert.Single(result);
        Assert.Equal(added1.GlobalId, result[0].GlobalId);
    }

    [Fact]
    public void ReturnEmpty_WhenNoIdsMatch()
    {
        var repo = new GameCardRepository();

        var result = repo.GetValues(new GameCardId(), new GameCardId());

        Assert.Empty(result);
    }

    [Fact]
    public void PreserveOrder_OfRequestedIds()
    {
        var repo = new GameCardRepository();
        var owner = new Player();

        var added1 = repo.Add(new Card
        {
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Black,
            CardName = 1,
            PlayCost = 10,
            Dp = 1000,
            SetId = "T-001",
        }, owner);
        var added2 = repo.Add(new Card
        {
            CardType = CardTypes.Option,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        var result = repo.GetValues(added1.GlobalId, added2.GlobalId).ToList();

        Assert.Equal(added1.GlobalId, result[0].GlobalId);
        Assert.Equal(added2.GlobalId, result[1].GlobalId);
    }

    [Fact]
    public void AllowDuplicateIds_InRequest()
    {
        var repo = new GameCardRepository();
        var owner = new Player();

        var added = repo.Add(new Card
        {
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Black,
            CardName = 1,
            PlayCost = 10,
            Dp = 1000,
            SetId = "T-001",
        }, owner);

        var result = repo.GetValues(added.GlobalId, added.GlobalId).ToList();

        Assert.Equal(2, result.Count);
    }
}