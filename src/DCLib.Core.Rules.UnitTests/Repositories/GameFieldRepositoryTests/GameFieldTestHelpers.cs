namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;

internal static class GameFieldTestHelpers
{
    public static Player CreatePlayer() => new();

    public static GameCard CreateCard(CardTypes type = CardTypes.Digimon)
        => new(new Card
        {
            CardType = type,
            CardName = 1,
            SetId = "T-001",
            CharacterColour = Colour.Purple,
            PlayCost = 3,
        }, new Player());

    public static GameCardId NewCardId() => new();

    public static GameCharacterId NewCharacterId() => new();
}