namespace DCLib.Core.Rules.UnitTests.Repositories.GameCardRepositoryTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using Xunit;

public sealed class SetFaceUpShould
{
    [Fact]
    public void CardsStartFaceDown()
    {
        var repo = new GameCardRepository();

        var gameCard = repo.Add(NewCard(), new Player());

        Assert.False(gameCard.IsFaceup);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StoreTheFaceUpStateOfTheCard(bool isFaceUp)
    {
        var repo = new GameCardRepository();
        var gameCard = repo.Add(NewCard(), new Player());
        repo.SetFaceUp(gameCard.GlobalId, !isFaceUp);

        var found = repo.SetFaceUp(gameCard.GlobalId, isFaceUp);

        Assert.True(found);
        Assert.Equal(isFaceUp, repo.Get(gameCard.GlobalId)!.IsFaceup);
    }

    [Fact]
    public void ReturnFalseWhenTheCardDoesNotExist()
    {
        var repo = new GameCardRepository();

        Assert.False(repo.SetFaceUp(new GameCardId(), true));
    }

    private static Card NewCard() => new()
    {
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Black,
        CardName = 1,
        PlayCost = 10,
        Dp = 1000,
        SetId = "T-001",
    };
}
