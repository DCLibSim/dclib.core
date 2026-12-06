namespace DCLib.Core.Rules.UnitTests.Repositories.GameCardRepositoryTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using Xunit;

public sealed class AddCardShould
{
    [Fact]
    public void AddCardSuccessfully()
    {
        // Arrange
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

        // Act
        var gameCard = repo.Add(card, owner);

        // Assert
        var stored = repo.Get(gameCard.GlobalId);
        Assert.NotNull(stored);
        Assert.Equal(gameCard, stored);
        Assert.Equal(owner, stored.Owner);
    }

    [Fact]
    public void KeepCardWhenSameCardAdded()
    {
        // Arrange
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
        var owner1 = new Player();
        var owner2 = new Player();

        // Act
        var first = repo.Add(card, owner1);

        // Re-add same card data
        var second = repo.Add(card, owner2);

        // Assert
        Assert.Equal(2, repo.GetValues(first.GlobalId, second.GlobalId).Count());
        Assert.NotNull(second);
        Assert.NotEqual(first.GlobalId, second.GlobalId);
        Assert.Equal(owner2, second.Owner);
    }
}