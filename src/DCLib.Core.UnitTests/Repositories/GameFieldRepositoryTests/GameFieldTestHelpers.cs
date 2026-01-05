namespace DCLib.Core.UnitTests.Repositories.GameFieldRepositoryTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Game.Types;

internal static class GameFieldTestHelpers
{
    public static Player CreatePlayer() => new();

    public static GameCard CreateCard(CardTypes type = CardTypes.Digimon)
        => new(new Card
        {
            CardType = type,
            CardName = 1,
            SetId = "T-001",
            Colour = Colour.Purple,
            Cost = 3,
        }, new Player());

    public static GameCardId NewCardId() => new();

    public static GameInstanceId NewInstanceId() => new();
}