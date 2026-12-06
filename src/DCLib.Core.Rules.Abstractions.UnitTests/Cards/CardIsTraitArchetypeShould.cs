namespace DCLib.Core.Rules.Abstractions.UnitTests.Cards;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;

/// <summary>
/// The card has three traits: one in archetypes 0x001 and 0x004, one in archetype 0x002, and one that is in no archetype.
/// A check passes when any one trait satisfies it, and a check naming several archetypes needs a single trait in all of them.
/// </summary>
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
            Traits =
            [
                Trait.Create(0x005, 3),
                Trait.Create(0x002, 0),
                Trait.Create(0x0123)
            ]
        };
        mockCard = new GameCard(cardData, 0);
    }

    [Theory]
    [InlineData(new ushort[] { 0x008 })]                // Nobody is in it.
    [InlineData(new ushort[] { 0x100, 0x200 })]
    [InlineData(new ushort[] { 0x006 })]                // 0x002 and 0x004 are on different traits.
    [InlineData(new ushort[] { 0x000 })]                // Asking about nothing.
    [InlineData(new ushort[] { 0x000, 0x008 })]
    [InlineData(new ushort[] { 0x400 })]                // An archetype that does not exist.
    public void ReturnFalseWhenNoTraitMatches(ushort[] archetypeValues)
    {
        var archetypes = archetypeValues.Select(c => new TraitArchetype(c)).ToArray();
        Assert.False(mockCard.IsTraitArchetype(archetypes));
    }

    [Theory]
    [InlineData(new ushort[] { 0x001 })]
    [InlineData(new ushort[] { 0x004 })]
    [InlineData(new ushort[] { 0x002 })]
    [InlineData(new ushort[] { 0x005 })]                // One trait is in both.
    [InlineData(new ushort[] { 0x008, 0x002 })]         // Any of the checks is enough.
    [InlineData(new ushort[] { 0x100, 0x004, 0x200 })]
    public void ReturnTrueWhenATraitMatches(ushort[] archetypeValues)
    {
        var archetypes = archetypeValues.Select(c => new TraitArchetype(c)).ToArray();
        Assert.True(mockCard.IsTraitArchetype(archetypes));
    }

    [Fact]
    public void NeverMatchBecauseOfATraitWithoutArchetypes()
    {
        var cardData = new Card
        {
            SetId = string.Empty,
            CardType = CardTypes.Digimon,
            CardName = 0,
            Traits = [Trait.Create(0x7fff), new Trait(0x07fe)]
        };
        var card = new GameCard(cardData, 0);

        Assert.False(card.IsTraitArchetype(new TraitArchetype(0x001), new TraitArchetype(0x3ff)));
    }
}
