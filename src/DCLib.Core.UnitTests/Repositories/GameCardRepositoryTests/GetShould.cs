namespace DCLib.Core.UnitTests.Repositories.GameCardRepositoryTests;

using Core.Repositories.GameCardRepository;
using Data;
using Data.Types;
using Game.Models;
using Game.Types;

public sealed class GetShould
{
    [Fact]
    public void ReturnCard_WhenCardExists()
    {
        var repo = new GameCardRepository();
        var card = new Card
        {
            CardType = CardTypes.Digimon,
            Colour = Colour.Black,
            CardName = 1,
            Cost = 10,
            SetId = "T-001",
        };
        var owner = new Player();

        var added = repo.Add(card, owner);

        var result = repo.Get(added.FieldId);

        Assert.NotNull(result);
        Assert.Equal(added.FieldId, result.FieldId);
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
            Colour = Colour.Black,
            CardName = 1,
            Cost = 10,
            SetId = "T-001",
        };
        var owner = new Player();

        var added = repo.Add(card, owner);

        var retrieved = repo.Get(added.FieldId);

        Assert.NotNull(repo.Get(added.FieldId));
        Assert.Equal(added.FieldId, retrieved?.FieldId);
    }
}