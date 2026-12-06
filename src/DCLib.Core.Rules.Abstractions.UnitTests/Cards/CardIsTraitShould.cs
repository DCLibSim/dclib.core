namespace DCLib.Core.Rules.Abstractions.UnitTests.Cards;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;

public sealed class CardIsTraitShould
{
    private readonly GameCard mockCard;

    public CardIsTraitShould()
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardType = CardTypes.Digimon,
            CardName = 0,
            CharacterColour = Colour.White,
            PlayCost = 5,
            Dp = 1000,
            Traits = [0x500, 0x511, 0x2f12, 0x1abc]
        };
        mockCard = new GameCard(cardData, 0);
    }

    [Theory]
    [InlineData(new ushort[] { 0x501 })]
    [InlineData(new ushort[] { 0x512,0xaaaa })]
    [InlineData(new ushort[] { 0xbccc,0x3f12 })]
    [InlineData(new ushort[] { 0xfffe,0x1afc,0xbc })]
    public void CardIsTraitShouldReturnFalseWhenNotMatched(ushort[] traitValues)
    {
        var traits = traitValues.Select(c => new Trait(c)).ToArray();
        Assert.False(mockCard.IsTrait(traits));
    }

    [Theory]
    [InlineData(new ushort[] { 0x500 })]
    [InlineData(new ushort[] { 0x511,0xaaaa })]
    [InlineData(new ushort[] { 0xbccc,0x2f12 })]
    [InlineData(new ushort[] { 0xfffe,0x1abc,0x00bc })]
    public void CardIsTraitShouldReturnTrueWhenMatched(ushort[] traitValues)
    {
        var traits = traitValues.Select(c => new Trait(c)).ToArray();
        Assert.True(mockCard.IsTrait(traits));
    }
}