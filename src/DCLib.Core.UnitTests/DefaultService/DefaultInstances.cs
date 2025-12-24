namespace DCLib.Core.UnitTests.DefaultService;

using Data;
using Data.Types;
using Game;

internal static class DefaultInstances
{
    public static readonly Card DefaultCard = new()
    {
        Archetypes = [],
        CardAliases = [],
        CardName = 1,
        CardType = CardTypes.Digimon,
        Colour = Colour.Black,
        Cost = 1,
        DP = 1000,
        Level = 1,
        SetId = "",
        Traits = [],
    };

    public static readonly Player DefaultPlayer = new(0);

    public static GameCard DefaultGameCard(Card? card = null)
    {
        return new (card ?? DefaultCard, DefaultPlayer, new DefaultAbilityService());
    }

    public static GameField DefaultField(params GameCard[] gameCards)
    {
        if (gameCards.Length == 0)
        {
            gameCards = [DefaultGameCard()];
        }
        
        return new(DefaultPlayer, gameCards);
    }
}