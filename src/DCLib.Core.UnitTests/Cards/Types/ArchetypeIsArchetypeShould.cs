namespace DCLib.Core.UnitTests.Cards.Types;

using DCLib.Core.Data.Types;

public sealed class ArchetypeIsArchetypeShould
{
    [Theory]
    [InlineData(0x1fff, 0x1fef)]
    [InlineData(0x2fff, 0xfbf)]
    [InlineData(0x0fef, 0xfcf)]
    [InlineData(0x1fff, 0x2fff)]
    [InlineData(0x4fff, 0x1fff)]
    public void IsArchetypeShouldReturnFalseWhenNotMatched(ushort cardValue, ushort checkValue)
    {
        var cardArchetype = new Archetype(cardValue);
        Assert.False(cardArchetype.IsArchetype(checkValue));
    }

    [Theory]
    [InlineData(0x1fff, 0xfff)]
    [InlineData(0x2fff, 0xfff)]
    [InlineData(0x0fef, 0xfef)]
    [InlineData(0x1fff, 0x1fff)]
    [InlineData(0x3fff, 0x1fff)]
    public void IsArchetypeShouldReturnTrueWhenMatched(ushort cardValue, ushort checkValue)
    {
        var cardArchetype = new Archetype(cardValue);
        Assert.True(cardArchetype.IsArchetype(checkValue));
    }
}
