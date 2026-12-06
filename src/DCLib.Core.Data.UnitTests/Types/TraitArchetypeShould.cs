namespace DCLib.Core.Data.UnitTests.Types;

using Data.Types;

/// <summary>
/// A trait archetype value is a set of archetypes, one bit each.
/// </summary>
public sealed class TraitArchetypeShould
{
    [Fact]
    public void CombineArchetypesWithOr()
    {
        TraitArchetype first = (ushort)0x001;
        TraitArchetype third = (ushort)0x004;

        Assert.Equal((TraitArchetype)(ushort)0x005, first | third);
    }

    [Theory]
    [InlineData(0x007, 0x005, true)]   // Has both asked-for archetypes.
    [InlineData(0x005, 0x005, true)]
    [InlineData(0x005, 0x007, false)]  // Lacks one of them.
    [InlineData(0x005, 0x002, false)]
    [InlineData(0x005, 0x000, false)]  // Asking about nothing never matches.
    [InlineData(0x000, 0x000, false)]
    public void ContainAllOfTheArchetypesAskedAbout(ushort set, ushort asked, bool expected)
    {
        Assert.Equal(expected, ((TraitArchetype)set).ContainsAll(asked));
    }

    [Theory]
    [InlineData(0x000, false)]  // Names nothing.
    [InlineData(0x001, true)]
    [InlineData(0x200, true)]
    [InlineData(0x3ff, true)]   // Every archetype.
    [InlineData(0x400, false)]  // An archetype that does not exist.
    [InlineData(0x8001, false)]
    public void BeValidOnlyWhenItNamesExistingArchetypes(ushort flags, bool expected)
    {
        Assert.Equal(expected, ((TraitArchetype)flags).IsValid);
    }

    [Fact]
    public void ReportAnEmptySet()
    {
        Assert.True(((TraitArchetype)(ushort)0).IsEmpty);
        Assert.False(((TraitArchetype)(ushort)1).IsEmpty);
    }
}
