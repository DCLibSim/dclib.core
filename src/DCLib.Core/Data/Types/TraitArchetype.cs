namespace DCLib.Core.Data.Types;

using DCLib.Core.Wrappers;

/// <summary>
/// A value object for a trait archetype.
/// </summary>
public readonly struct TraitArchetype : IValueWrapper<TraitArchetype>
{
    private readonly byte value;

    /// <summary>
    /// Default constructor.
    /// </summary>
    /// <param name="value">A small integer value.</param>
    public TraitArchetype(byte value) {
        this.value = value;
    }

    /// <inheritdoc/>
    public int CompareTo(TraitArchetype other)
    {
        return value.CompareTo(other.value);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is TraitArchetype other && Equals(other);
    }

    /// <inheritdoc/>
    public bool Equals(TraitArchetype other)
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
    /// A default conversion from a byte to a trait archetype object.
    /// </summary>
    /// <param name="value">The small integer.</param>
    /// <returns>The trait archetype object.</returns>
    public static implicit operator TraitArchetype(byte value) => new(value);

    /// <summary>
    /// An implicit conversion from a trait archetype object to a trait.
    /// </summary>
    /// <param name="traitArchetype">The trait archetype.</param>
    /// <returns>The trait object.</returns>
    public static implicit operator Trait(TraitArchetype traitArchetype) => new(traitArchetype.value);
}