namespace DCLib.Core.Rules.UnitTests.Repositories.GameCardRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using Rules.Repositories.GameCardRepository;

public sealed class GetShould
{
    [Fact]
    public void ReturnCard_WhenCardExists()
    {
        var repo = new GameCardRepository();
        var card = new Card
        {
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Black,
            CardName = 1,
            PlayCost = 10,
            Dp = 1000,
            SetId = "T-001",
        };
        var owner = new Player();

        var added = repo.Add(card, owner);

        var result = repo.Get(added.GlobalId);

        Assert.NotNull(result);
        Assert.Equal(added.GlobalId, result.GlobalId);
    }

    [Fact]
    public void ReturnNull_WhenCardDoesNotExist()
    {
        var repo = new GameCardRepository();

        var result = repo.Get(new GameCardId());

        Assert.Null(result);
    }

    [Fact]
    public void NotRemoveCard_WhenGetting()
    {
        var repo = new GameCardRepository();
        var card = new Card
        {
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Black,
            CardName = 1,
            PlayCost = 10,
            Dp = 1000,
            SetId = "T-001",
        };
        var owner = new Player();

        var added = repo.Add(card, owner);

        var retrieved = repo.Get(added.GlobalId);

        Assert.NotNull(repo.Get(added.GlobalId));
        Assert.Equal(added.GlobalId, retrieved?.GlobalId);
    }
}