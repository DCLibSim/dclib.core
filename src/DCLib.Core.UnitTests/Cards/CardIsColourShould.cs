namespace DCLib.Core.UnitTests.Cards;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;

public sealed class CardIsColourShould
{
    [Theory]
    [InlineData(Colour.Purple, Colour.Red)]
    [InlineData(Colour.Black|Colour.Red, Colour.Blue)]
    [InlineData(Colour.Black|Colour.Blue, Colour.White)]
    [InlineData(Colour.Black|Colour.Green|Colour.Purple, Colour.Blue)]
    [InlineData(Colour.Black|Colour.Green|Colour.Purple, Colour.Red|Colour.Blue)]
    [InlineData(Colour.Black|Colour.Green|Colour.Purple, Colour.Red|Colour.Blue|Colour.White|Colour.Yellow)]
    public void CardIsColourShouldReturnFalse_WhenNotMatched(Colour cardColours, Colour colours)
    {
        var card = new GameCard
        {
            CardData = new Card
            {
                SetId = string.Empty,
                CardName = 0,
                CardType = CardTypes.Digimon,
                Colour = cardColours,
                Cost = 5,
            },
            Owner = 0,
            Controller = 0
        };
        Assert.False(card.IsColour(colours));
    }

    [Theory]
    [InlineData(Colour.Red, Colour.Red)]
    [InlineData(Colour.Black|Colour.Red, Colour.Red)]
    [InlineData(Colour.Black|Colour.Blue, Colour.Black)]
    [InlineData(Colour.Black|Colour.Green|Colour.Purple, Colour.Purple)]
    [InlineData(Colour.Black|Colour.Green|Colour.Purple, Colour.Red|Colour.Black)]
    public void CardIsColourShouldReturnTrue_WhenMatched(Colour cardColours, Colour colours)
    {
        var card = new GameCard
        {
            CardData = new Card
            {
                SetId = string.Empty,
                CardType = CardTypes.Digimon,
                CardName = 0,
                Colour = cardColours,
                Cost = 5,
            },
            Owner = 0,
            Controller = 0
        };
        Assert.True(card.IsColour(colours));
    }
}