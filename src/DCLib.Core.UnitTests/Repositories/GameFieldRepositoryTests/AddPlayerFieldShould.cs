namespace DCLib.Core.UnitTests.Repositories.GameFieldRepositoryTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using DCLib.Core.Repositories.GameFieldRepository;

public sealed class AddPlayerFieldShould
{
    [Fact]
    public void CreateFieldAndPopulateDecks()
    {
        var repo = new GameFieldRepository();
        var player = GameFieldTestHelpers.CreatePlayer();

        var cards = new[]
        {
            new GameCard(new Card
            {
                CardType = CardTypes.Digimon,
                CardName = 1,
                SetId = "T-001",
                Colour = Colour.Purple,
                Cost = 3,
            }, player),
            new GameCard(new Card
            {
                CardType = CardTypes.DigiEgg,
                CardName = 1,
                SetId = "T-001",
                Colour = Colour.Purple,
                Cost = -1,
            }, player),
        };

        repo.AddPlayerField(player, cards);

        Assert.Single(repo.GetCardsInDeck(player));
        Assert.Single(repo.GetCardsInDigiEggDeck(player));
    }

    [Fact]
    public void OverwriteExistingField()
    {
        var repo = new GameFieldRepository();
        var player = GameFieldTestHelpers.CreatePlayer();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddPlayerField(player, Array.Empty<GameCard>());

        Assert.Empty(repo.GetCardsInDeck(player));
    }
}