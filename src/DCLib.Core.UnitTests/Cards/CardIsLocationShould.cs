namespace DCLib.Core.UnitTests.Cards;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.UnitTests.DefaultService;

public sealed class CardIsLocationShould
{
    [Theory]
    [InlineData(Location.Deck, Location.BattleArea)]
    [InlineData(Location.Deck, Location.BattleArea|Location.Security)]
    [InlineData(Location.Deck|Location.Revealed, Location.Deck)]
    [InlineData(Location.Deck|Location.Revealed, Location.Revealed)]
    public void CardIsLocationShouldReturnFalse_WhenNotMatched(Location cardLocation, Location searchLocations)
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardName = 0,
            CardType = CardTypes.Digimon,
            Colour = Colour.None,
            Cost = 5,
        };
        var card = new GameCard(cardData, 0, new DefaultAbilityService())
        {
            CardLocation = cardLocation
        };
        Assert.False(card.IsLocation(searchLocations));
    }

    [Theory]
    [InlineData(Location.Deck, Location.Deck)]
    [InlineData(Location.Deck, Location.BattleArea | Location.Security | Location.Deck)]
    [InlineData(Location.Deck | Location.Revealed, Location.Deck | Location.Revealed)]
    public void CardIsLocationShouldReturnTrue_WhenMatched(Location cardLocation, Location searchLocations)
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardType = CardTypes.Digimon,
            CardName = 0,
            Colour = Colour.None,
            Cost = 5,
        };
        var card = new GameCard(cardData, 0, new DefaultAbilityService())
        {
            CardLocation = cardLocation
        };
        Assert.True(card.IsLocation(searchLocations));
    }
}
