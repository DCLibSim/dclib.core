namespace DCLib.Core.Data.Types;

using Wrappers;

/// <summary>
/// A set of trait archetypes, stored as flags: one bit per archetype.
/// </summary>
/// <remarks>
/// <para>
/// Each trait archetype is one bit, so a value of <c>0x001</c> is the first archetype, <c>0x002</c> the second, <c>0x004</c> the third, and so on up
/// to <c>0x200</c>. That is <see cref="FlagCount"/> archetypes in total. Combine archetypes with <c>|</c> (for example <c>0x001 | 0x004</c> is "the first and
/// the third"). A value of 0 is the empty set: it names no archetype, and it never matches anything.
/// </para>
/// <para>
/// A <see cref="Trait"/> that belongs to archetypes carries these same flags inside its own value; see <see cref="Trait"/> for the layout.
/// Assigning a bit to an archetype is a data decision: once a bit is given to an archetype it must keep that meaning,
/// because the trait values stored with every card contain it.
/// </para>
/// </remarks>
public readonly struct TraitArchetype : IValueWrapper<TraitArchetype>
{
    /// <summary>
    /// The number of different trait archetypes that can be told apart.
    /// </summary>
    public const int FlagCount = 10;

    /// <summary>
    /// Every archetype flag set at once: the largest valid value.
    /// </summary>
    public const ushort AllFlags = 0x03ff;

    private readonly ushort value;

    /// <summary>
    /// Default constructor.
    /// </summary>
    /// <param name="value">The archetype flags. Use <see cref="IsValid"/> to check them.</param>
    public TraitArchetype(ushort value)
    {
        this.value = value;
    }

    /// <summary>
    /// The raw archetype flags.
    /// </summary>
    public ushort Flags => value;

    /// <summary>
    /// Whether this names no archetype at all.
    /// </summary>
    public bool IsEmpty => value == 0;

    /// <summary>
    /// Whether this names at least one archetype, and only archetypes that exist (no bit above <see cref="FlagCount"/>).
    /// </summary>
    public bool IsValid => value != 0 && (value & ~AllFlags) == 0;

    /// <summary>
    /// Whether every archetype in <paramref name="other"/> is also in this set.
    /// </summary>
    /// <param name="other">The archetypes being asked about.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="other"/> names at least one archetype and this set has all of them.
    /// An empty <paramref name="other"/> is never contained, so asking about nothing never matches.
    /// </returns>
    public bool ContainsAll(TraitArchetype other)
    {
        return other.value != 0 && (value & other.value) == other.value;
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
    /// A default conversion from a ushort to a trait archetype object.
    /// </summary>
    /// <param name="value">The archetype flags.</param>
    /// <returns>The trait archetype object.</returns>
    public static implicit operator TraitArchetype(ushort value) => new(value);

    /// <summary>
    /// Combines two sets of archetypes into one that has every archetype from both.
    /// </summary>
    /// <param name="left">The first set.</param>
    /// <param name="right">The second set.</param>
    /// <returns>The union of the two sets.</returns>
    public static TraitArchetype operator |(TraitArchetype left, TraitArchetype right) => new((ushort)(left.value | right.value));

    /// <summary>
    /// An equivalency check between two sets of archetypes.
    /// </summary>
    /// <param name="left">The first set.</param>
    /// <param name="right">The second set.</param>
    /// <returns>If both have exactly the same archetypes.</returns>
    public static bool operator ==(TraitArchetype left, TraitArchetype right) => left.Equals(right);

    /// <summary>
    /// A non-equivalency check between two sets of archetypes.
    /// </summary>
    /// <param name="left">The first set.</param>
    /// <param name="right">The second set.</param>
    /// <returns>If the two sets differ.</returns>
    public static bool operator !=(TraitArchetype left, TraitArchetype right) => !left.Equals(right);
}
