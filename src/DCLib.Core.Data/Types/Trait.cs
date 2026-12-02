namespace DCLib.Core.Data.Types;

using Wrappers;

/// <summary>
/// A value-type object for a trait.
/// </summary>
public readonly struct Trait : IValueWrapper<Trait>
{
    private readonly ushort value;

    /// <summary>
    /// The default constructor for a new trait object.
    /// </summary>
    /// <param name="value">A short integer.</param>
    public Trait(ushort value) {
        this.value = value;
    }

    /// <inheritdoc/>
    public int CompareTo(Trait other)
    {
        return value.CompareTo(other.value);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is Trait other && Equals(other);
    }

    /// <inheritdoc/>
    public bool Equals(Trait other)
    {
        return value == other.value;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return value.GetHashCode();
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return value.ToString();
    }

    /// <summary>
    /// An implicit conversion for creating a new trait object.
    /// </summary>
    /// <param name="value">The short value to use to create the trait object.</param>
    /// <returns>The new trait object created.</returns>
    public static implicit operator Trait(ushort value) => new(value);

    /// <summary>
    /// An explicit conversion to the trait's number, for scripting hosts that identify traits by number.
    /// </summary>
    /// <param name="trait">The trait to get the number of.</param>
    /// <returns>The number of the trait.</returns>
    public static explicit operator ushort(Trait trait) => trait.value;

    /// <summary>
    /// An equivalency check between two traits.
    /// </summary>
    /// <param name="left">The first trait to check.</param>
    /// <param name="right">The second trait to check.</param>
    /// <returns>If the two traits are the same.</returns>
    public static bool operator ==(Trait left, Trait right) => left.Equals(right);

    /// <summary>
    /// A non-equivalency check between two traits.
    /// </summary>
    /// <param name="left">The first trait to check.</param>
    /// <param name="right">The second trait to check.</param>
    /// <returns>If the two traits are different.</returns>
    public static bool operator !=(Trait left, Trait right) => !left.Equals(right);

    /// <summary>
    /// Verifies if the trait is part of another archetype.
    /// </summary>
    /// <param name="traitArchetype">The archetype to check it will be part of.</param>
    /// <returns>If this trait belongs to the trait archetype.</returns>
    public bool IsArchetype(TraitArchetype traitArchetype)
    {
        Trait trait = traitArchetype;
        return (value & trait.value) == trait.value;
    }
}