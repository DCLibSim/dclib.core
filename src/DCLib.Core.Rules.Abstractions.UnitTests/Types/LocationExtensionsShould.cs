namespace DCLib.Core.Rules.Abstractions.UnitTests.Types;

using DCLib.Core.Rules.Abstractions.Types;

public sealed class LocationExtensionsShould
{
    [Theory]
    [InlineData(Location.Deck, false)]
    [InlineData(Location.DigiEggDeck, false)]
    [InlineData(Location.Hand, false)]
    [InlineData(Location.Security, false)]
    [InlineData(Location.Trash, true)]
    [InlineData(Location.BreedingArea, true)]
    [InlineData(Location.BattleArea, true)]
    [InlineData(Location.Playing, true)]
    [InlineData(Location.BattleArea | Location.TopCard, true)]
    [InlineData(Location.BattleArea | Location.DigivolutionCard, true)]
    [InlineData(Location.BattleArea | Location.LinkedCard, true)]
    [InlineData(Location.Playing | Location.TopCard, true)]
    public void GetTheDefaultFaceUpStateOfEachZone(Location location, bool expected)
    {
        Assert.Equal(expected, location.GetDefaultFaceUp());
    }

    [Theory]
    [InlineData(Location.Unknown)]
    [InlineData(Location.Removed)]
    public void HaveNoDefaultForLocationsThatAreNotZones(Location location)
    {
        Assert.Null(location.GetDefaultFaceUp());
    }
}
