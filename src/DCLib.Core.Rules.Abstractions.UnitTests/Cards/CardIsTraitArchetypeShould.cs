namespace DCLib.Core.Rules.Abstractions.UnitTests.Cards;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;

public sealed class CardIsTraitArchetypeShould
{
    private readonly GameCard mockCard;

    public CardIsTraitArchetypeShould()
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardType = CardTypes.Digimon,
            CardName = 0,
            CharacterColour = Colour.White,
            PlayCost = 5,
            Dp = 1000,
            Traits = [0x501, 0x514]
        };
        mockCard = new GameCard(cardData, 0);
    }

    [Theory]
    [InlineData(new byte[] { 0x02 })]
    [InlineData(new byte[] { 0x05 })]
    [InlineData(new byte[] { 0x07 })]
    [InlineData(new byte[] { 0x08, 0x20 })]
    [InlineData(new byte[] { 0x30, 0x40 })]
    [InlineData(new byte[] { 0x80, 0xbc })]
    public void CardIsTraitShouldReturnFalseWhenNotMatched(byte[] traitValues)
    {
        var traits = traitValues.Select(c => new TraitArchetype(c)).ToArray();
        Assert.False(mockCard.IsTraitArchetype(traits));
    }

    [Theory]
    [InlineData(new byte[] { 0x01 })]
    [InlineData(new byte[] { 0x04 })]
    [InlineData(new byte[] { 0x10 })]
    [InlineData(new byte[] { 0x14 })]
    [InlineData(new byte[] { 0x01, 0x04 })]
    [InlineData(new byte[] { 0x10, 0x05 })]
    [InlineData(new byte[] { 0x80, 0x04, 0xbc })]
    public void CardIsTraitShouldReturnTrueWhenMatched(byte[] traitValues)
    {
        var traits = traitValues.Select(c => new TraitArchetype(c)).ToArray();
        Assert.True(mockCard.IsTraitArchetype(traits));
    }
}