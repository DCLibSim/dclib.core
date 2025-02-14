namespace DCLib.Core.Data.Types;

using DCLib.Core.Wrappers;

public readonly struct TraitArchetype : IValueWrapper<TraitArchetype>
{
    private readonly byte value;

    public TraitArchetype(byte value) {
        this.value = value;
    }

    public int CompareTo(TraitArchetype other)
    {
        return value.CompareTo(other.value);
    }

    public override bool Equals(object? obj)
    {
        return obj is TraitArchetype other && Equals(other);
    }

    public bool Equals(TraitArchetype other)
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

    public static implicit operator TraitArchetype(byte value) => new(value);

    public static implicit operator Trait(TraitArchetype traitArchetype) => new(traitArchetype.value);
}