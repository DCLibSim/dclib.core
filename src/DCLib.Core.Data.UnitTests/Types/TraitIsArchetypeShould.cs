namespace DCLib.Core.Data.UnitTests.Types;

using Data.Types;

/// <summary>
/// A trait is in a trait archetype when it has the marker bit and carries the archetype's flag. A check naming several archetypes needs all of them.
/// </summary>
public sealed class TraitIsArchetypeShould
{
    [Theory]
    [InlineData(0x001, 0, 0x001)]    // The only archetype it has.
    [InlineData(0x005, 4, 0x001)]    // One of two.
    [InlineData(0x005, 4, 0x004)]    // The other of two.
    [InlineData(0x005, 4, 0x005)]    // A check for both, and it has both.
    [InlineData(0x3ff, 31, 0x200)]   // The last archetype, from every archetype.
    [InlineData(0x200, 31, 0x200)]
    [InlineData(0x001, 31, 0x001)]   // A full distinctor never reads as a flag.
    public void BelongToAnArchetypeItHasEveryFlagOf(ushort traitFlags, byte distinctor, ushort check)
    {
        var trait = Trait.Create(traitFlags, distinctor);

        Assert.True(trait.IsArchetype(check));
    }

    [Theory]
    [InlineData(0x001, 0, 0x002)]    // A different archetype.
    [InlineData(0x005, 4, 0x002)]
    [InlineData(0x001, 0, 0x003)]    // Needs both, has only one.
    [InlineData(0x200, 31, 0x100)]
    [InlineData(0x001, 31, 0x002)]   // The distinctor bits (all set) are not flags.
    [InlineData(0x001, 0, 0x000)]    // Asking about nothing never matches.
    [InlineData(0x3ff, 0, 0x000)]
    [InlineData(0x001, 0, 0x400)]    // An archetype that does not exist.
    public void NotBelongToAnArchetypeItLacksAFlagOf(ushort traitFlags, byte distinctor, ushort check)
    {
        var trait = Trait.Create(traitFlags, distinctor);

        Assert.False(trait.IsArchetype(check));
    }

    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x070a)]
    [InlineData(0xfffe)]
    [InlineData(0x07fe)]  // Every flag position set, but the marker bit is not, so these bits are distinctor.
    public void NeverBelongToAnArchetypeWithoutTheMarkerBit(ushort rawTrait)
    {
        var trait = new Trait(rawTrait);

        Assert.False(trait.IsArchetype(0x001));
        Assert.False(trait.IsArchetype(0x3ff));
        Assert.False(trait.IsArchetype(0x000));
    }

    [Fact]
    public void NeverBelongToAnArchetypeWhenMarkedWithoutFlags()
    {
        var malformed = new Trait(0x0801);

        Assert.False(malformed.IsArchetype(0x001));
    }
}
