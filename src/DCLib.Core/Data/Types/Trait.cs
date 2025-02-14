namespace DCLib.Core.Data.Types;

using DCLib.Core.Wrappers;

public readonly struct Trait : IValueWrapper<Trait>
{
    private readonly ushort value;

    public Trait(ushort value) {
        this.value = value;
    }

    public int CompareTo(Trait other)
    {
        return value.CompareTo(other.value);
    }

    public override bool Equals(object? obj)
    {
        return obj is Trait other && Equals(other);
    }

    public bool Equals(Trait other)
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

    public static implicit operator Trait(ushort value) => new(value);

    public static bool operator ==(Trait left, Trait right) => left.Equals(right);

    public static bool operator !=(Trait left, Trait right) => !left.Equals(right);

    public bool IsArchetype(TraitArchetype traitArchetype)
    {
        Trait trait = traitArchetype;
        return (value & trait.value) == trait.value;
    }
}