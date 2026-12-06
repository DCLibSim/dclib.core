namespace DCLib.Core.Data.UnitTests.Types;

using Data.Types;

/// <summary>
/// A trait is one ushort. Bit 0 says whether it belongs to trait archetypes, so odd values are in archetypes and even values are not.
/// Without archetypes, bits 1-15 are the distinctor. With archetypes, bits 1-10 are one flag per archetype and bits 11-15 are the distinctor.
/// </summary>
public sealed class TraitLayoutShould
{
    [Theory]
    [InlineData(0, 0x0000)]
    [InlineData(901, 0x070a)]        // 901 * 2.
    [InlineData(0x7fff, 0xfffe)]     // The largest: every bit above the marker.
    public void StoreATraitWithoutArchetypesAsItsDistinctor(ushort distinctor, ushort expectedValue)
    {
        var trait = Trait.Create(distinctor);

        Assert.Equal(expectedValue, trait.Value);
        Assert.False(trait.HasArchetypes);
        Assert.True(trait.Archetypes.IsEmpty);
        Assert.Equal(distinctor, trait.Distinctor);
        Assert.True(trait.IsValid);
    }

    [Theory]
    [InlineData(0x001, 0, 0x0003)]   // The first archetype: flag bit 1, plus the marker.
    [InlineData(0x001, 31, 0xf803)]  // Largest distinctor, still not touching the flag bits.
    [InlineData(0x003, 7, 0x3807)]   // The first two archetypes.
    [InlineData(0x200, 31, 0xfc01)]  // The last archetype: flag bit 10.
    [InlineData(0x3ff, 0, 0x07ff)]   // Every archetype.
    public void StoreATraitInArchetypesAsMarkerFlagsAndDistinctor(ushort flags, byte distinctor, ushort expectedValue)
    {
        var trait = Trait.Create(flags, distinctor);

        Assert.Equal(expectedValue, trait.Value);
        Assert.True(trait.HasArchetypes);
        Assert.Equal((TraitArchetype)flags, trait.Archetypes);
        Assert.Equal(distinctor, trait.Distinctor);
        Assert.True(trait.IsValid);
    }

    [Fact]
    public void HoldThirtyTwoDifferentTraitsInOneSetOfArchetypes()
    {
        var traits = Enumerable.Range(0, 32).Select(distinctor => Trait.Create(0x005, (byte)distinctor)).ToHashSet();

        Assert.Equal(32, traits.Count);
        Assert.All(traits, trait => Assert.Equal((TraitArchetype)0x005, trait.Archetypes));
    }

    [Fact]
    public void RefuseADistinctorThatNeedsMoreThanFifteenBitsWithoutArchetypes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Trait.Create(0x8000));
    }

    [Fact]
    public void RefuseADistinctorThatNeedsMoreThanFiveBitsWithArchetypes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Trait.Create(0x001, 32));
    }

    [Theory]
    [InlineData(0x000)]  // No archetype at all.
    [InlineData(0x400)]  // An eleventh archetype, which does not exist.
    [InlineData(0x8000)]
    public void RefuseArchetypesThatAreEmptyOrUnknown(ushort flags)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Trait.Create(flags, 0));
    }

    [Fact]
    public void ReportAMarkedTraitWithoutArchetypesAsInvalid()
    {
        // The marker bit says "has archetypes", but no flag is set.
        var trait = new Trait(0x0801);

        Assert.True(trait.HasArchetypes);
        Assert.False(trait.IsValid);
    }

    [Fact]
    public void MakeEveryTraitInArchetypesOddAndEveryOtherTraitEven()
    {
        for (var distinctor = 0; distinctor <= Trait.MaxDistinctorWithoutArchetypes; distinctor++)
        {
            Assert.True(Trait.Create((ushort)distinctor).Value % 2 == 0);
        }

        for (ushort flags = 1; flags <= TraitArchetype.AllFlags; flags++)
        {
            for (byte distinctor = 0; distinctor <= Trait.MaxDistinctorWithArchetypes; distinctor++)
            {
                Assert.True(Trait.Create(flags, distinctor).Value % 2 == 1);
            }
        }
    }

    [Fact]
    public void RoundTripEveryValueThatFollowsTheLayout()
    {
        var invalid = 0;
        for (var raw = 0; raw <= ushort.MaxValue; raw++)
        {
            var trait = new Trait((ushort)raw);
            if (!trait.IsValid)
            {
                invalid++;
                continue;
            }

            var rebuilt = trait.HasArchetypes
                ? Trait.Create(trait.Archetypes, (byte)trait.Distinctor)
                : Trait.Create(trait.Distinctor);
            Assert.Equal(trait, rebuilt);
        }

        // The only values that break the layout are the 32 that set the marker without any flag.
        Assert.Equal(32, invalid);
    }

    [Fact]
    public void TreatTheWholeValueAsTheIdentity()
    {
        Assert.Equal(Trait.Create(0x001, 3), Trait.Create(0x001, 3));
        Assert.NotEqual(Trait.Create(0x001, 3), Trait.Create(0x001, 4));  // Different distinctor.
        Assert.NotEqual(Trait.Create(0x001, 3), Trait.Create(0x003, 3));  // Different archetypes.
        Assert.NotEqual(Trait.Create(3), Trait.Create(0x001, 3));         // Same distinctor, but one has archetypes.
    }
}
