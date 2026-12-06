namespace DCLib.Core.Rules.Abstractions.UnitTests.Cards;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;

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
        var cardData = new Card
        {
            SetId = string.Empty,
            CardName = 0,
            CardType = CardTypes.Digimon,
            CharacterColour = cardColours,
            PlayCost = 5,
            Dp = 1000,
        };
        var card = new GameCard(cardData, 0);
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
        var cardData = new Card
        {
            SetId = string.Empty,
            CardType = CardTypes.Digimon,
            CardName = 0,
            CharacterColour = cardColours,
            PlayCost = 5,
            Dp = 1000,
        };
        var card = new GameCard(cardData, 0);
        Assert.True(card.IsColour(colours));
    }
}