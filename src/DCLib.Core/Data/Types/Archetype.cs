namespace DCLib.Core.Data.Types;

using DCLib.Core.Wrappers;

public readonly struct Archetype : IValueWrapper<Archetype>
{
    private readonly ushort value;

    public Archetype(ushort value)
    {
        this.value = value;
    }

    public int CompareTo(Archetype other)
    {
        return value.CompareTo(other.value);
    }

    public override bool Equals(object? obj)
    {
        return obj is Archetype other && Equals(other);
    }

    public bool Equals(Archetype other)
    {
        return value == other.value;
    }

    public override int GetHashCode()
    {
        return value.GetHashCode();
    }

    public override string ToString()
    {
        return value.ToString();
    }

    public static implicit operator Archetype(ushort value) => new(value);

    public static bool operator ==(Archetype left, Archetype right) => left.Equals(right);

    public static bool operator !=(Archetype left, Archetype right) => !left.Equals(right);

    public bool IsArchetype(Archetype other)
    {
        // Extract the lower 12 bits of the archetype, and check their value matches.
        var leftArchetype = value & 0x0fff;
        var rightArchetype = other.value & 0x0fff;
        if (leftArchetype != rightArchetype)
        {
            return false;
        }

        // Extract the upper 4 bits of the archetype, and check that the current archetype
        // the flags.
        var leftFlags = value & 0xf000;
        var rightFlags = other.value & 0xf000;
        return (leftFlags & rightFlags) == rightFlags;
    }
}