namespace DCLib.Core.UnitTests.DefaultService;

using Data;
using Data.Types;
using Game;

internal static class DefaultInstances
{
    public static Card DefaultCard = new()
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
    
    public static Player DefaultPlayer = new(0);
    
    public static GameCard DefaultGameCard = new(DefaultCard, DefaultPlayer, new DefaultAbilityService());
    
    public static GameField DefaultField = new(DefaultPlayer, [DefaultGameCard]);
}