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
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        var removed = repo.Remove(added.GlobalId);

        Assert.True(removed);
        Assert.Null(repo.Get(added.GlobalId));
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
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        Assert.True(repo.Remove(added.GlobalId));
        Assert.False(repo.Remove(added.GlobalId));
    }

    [Fact]
    public void NotRemoveOtherCards()
    {
        var repo = new GameCardRepository();
        var owner = new Player();

        var added1 = repo.Add(new Card
        {
            CardType = CardTypes.Option,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);
        var added2 = repo.Add(new Card
        {
            CardType = CardTypes.Tamer,
            CharacterColour = Colour.Black,
            CardName = 2,
            PlayCost = 5,
            SetId = "T-001",
        }, owner);

        repo.Remove(added1.GlobalId);

        Assert.NotNull(repo.Get(added2.GlobalId));
    }
}