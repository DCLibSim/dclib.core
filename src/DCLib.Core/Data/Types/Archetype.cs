namespace DCLib.Core.Data.Types;

using DCLib.Core.Wrappers;

/// <summary>
/// A value type object for archetype.
/// </summary>
public readonly struct Archetype : IValueWrapper<Archetype>
{
    private readonly ushort value;

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="value"></param>
    public Archetype(ushort value)
    {
        this.value = value;
    }

    /// <inheritdoc/>
    public int CompareTo(Archetype other)
    {
        return value.CompareTo(other.value);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is Archetype other && Equals(other);
    }

    /// <inheritdoc/>
    public bool Equals(Archetype other)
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
    /// Implicit operator for converting a ushort into an <see cref="Archetype"/>.
    /// </summary>
    /// <param name="value">The ushort value to compare it to.</param>
    /// <returns></returns>
    public static implicit operator Archetype(ushort value) => new(value);

    /// <summary>
    /// Implicit operator for performing an equality check.
    /// </summary>
    /// <param name="left">The first archetype being compared.</param>
    /// <param name="right">The second archetype being compared.</param>
    /// <returns>If the two archetypes match.</returns>
    public static bool operator ==(Archetype left, Archetype right) => left.Equals(right);

    /// <summary>
    /// Implicit operator for performing an inequality check.
    /// </summary>
    /// <param name="left">The first archetype being compared.</param>
    /// <param name="right">The second archetype being compared.</param>
    /// <returns>If the two archetypes are different.</returns>
    public static bool operator !=(Archetype left, Archetype right) => !left.Equals(right);

    /// <summary>
    /// A public method for helping to check if an archetype belongs
    /// as a subset of another archetype.
    /// </summary>
    /// <param name="other">The other archetype.</param>
    /// <returns>If the second archetype is part of this archetype.</returns>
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