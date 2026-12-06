namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using Rules.Repositories.GameFieldRepository;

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
                CharacterColour = Colour.Purple,
                PlayCost = 3,
                Dp = 1000,
            }, player),
            new GameCard(new Card
            {
                CardType = CardTypes.DigiEgg,
                CardName = 1,
                SetId = "T-001",
                CharacterColour = Colour.Purple,
                PlayCost = -1,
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