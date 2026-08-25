namespace DCLib.Core.Rules.UnitTests.Repositories.GameCardRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using Rules.Repositories.GameCardRepository;

public sealed class RemoveShould
{
    [Fact]
    public void RemoveCard_WhenCardExists()
    {
        var repo = new GameCardRepository();
        var owner = new Player();

        var added = repo.Add(new Card
        {
            CardType = CardTypes.Option,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        var removed = repo.Remove(added.FieldId);

        Assert.True(removed);
        Assert.Null(repo.Get(added.FieldId));
    }

    [Fact]
    public void ReturnFalse_WhenCardDoesNotExist()
    {
        var repo = new GameCardRepository();

        var removed = repo.Remove(new GameCardId());

        Assert.False(removed);
    }

    [Fact]
    public void ReturnFalse_WhenRemovingSameCardTwice()
    {
        var repo = new GameCardRepository();
        var owner = new Player();

        var added = repo.Add(new Card
        {
            CardType = CardTypes.Option,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        Assert.True(repo.Remove(added.FieldId));
        Assert.False(repo.Remove(added.FieldId));
    }

    [Fact]
    public void NotRemoveOtherCards()
    {
        var repo = new GameCardRepository();
        var owner = new Player();

        var added1 = repo.Add(new Card
        {
            CardType = CardTypes.Option,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);
        var added2 = repo.Add(new Card
        {
            CardType = CardTypes.Tamer,
            Colour = Colour.Black,
            CardName = 2,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        repo.Remove(added1.FieldId);

        Assert.NotNull(repo.Get(added2.FieldId));
    }
}