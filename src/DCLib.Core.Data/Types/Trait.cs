namespace DCLib.Core.Data.Types;

using Wrappers;

/// <summary>
/// A value-type object for a trait. It is one <see cref="ushort"/> that says both which trait it is and which trait archetypes it belongs to,
/// so a trait can be checked without looking anything up.
/// </summary>
/// <remarks>
/// <para>
/// <b>Layout.</b> The lowest bit (bit 0, <see cref="ArchetypeMarker"/>) says whether the trait belongs to any trait archetype, so
/// <b>every odd value is a trait in archetypes and every even value is not</b>. The distinctor, the part that grows as more traits are added, sits at the top.
/// </para>
/// <code>
/// no archetype:   ddddddddddddddd 0      bits 1-15: the distinctor (up to 32,768 traits), bit 0 clear
/// has archetypes: ddddd ffffffffff 1     bits 11-15: the distinctor (up to 32 traits per set of archetypes), bits 1-10: the archetype flags, bit 0 set
/// </code>
/// <list type="bullet">
/// <item><description>
/// <b>Archetype-less traits</b> (the large majority) use every bit above the marker as the distinctor. That is where the many plain traits live.
/// A plain trait is stored as its distinctor times two.
/// </description></item>
/// <item><description>
/// <b>Traits in archetypes</b> carry one flag bit per archetype (see <see cref="TraitArchetype"/>), so a trait can be in none, one or several, with no extra cost.
/// The 5-bit distinctor only has to tell apart traits that are in exactly the same set of archetypes, so one set can hold up to
/// <see cref="MaxDistinctorWithArchetypes"/> + 1 traits (32), however many traits the other sets hold.
/// </description></item>
/// </list>
/// <para>
/// Because the distinctor is the top field, widening a trait to a <see cref="uint"/> later only adds distinctor bits: every stored value stays valid.
/// </para>
/// <para>
/// <b>Equality is the whole value.</b> Two traits are the same trait only when every bit matches, including the flags. Because the flags are part of the value,
/// giving an existing trait a new archetype changes its value, so anything that refers to the trait by value (a stored card, a script constant) must be
/// regenerated from the same list of traits. Build traits with <see cref="Create(ushort)"/> and <see cref="Create(TraitArchetype, byte)"/> so
/// the layout is always respected.
/// </para>
/// </remarks>
public readonly struct Trait : IValueWrapper<Trait>
{
    /// <summary>
    /// The bit that marks a trait as belonging to at least one trait archetype: it is set on every odd value.
    /// </summary>
    public const ushort ArchetypeMarker = 0x0001;

    /// <summary>
    /// The largest distinctor of a trait that has no archetype (15 bits, stored in bits 1-15).
    /// </summary>
    public const ushort MaxDistinctorWithoutArchetypes = 0x7fff;

    /// <summary>
    /// The largest distinctor of a trait that has archetypes (5 bits, stored in bits 11-15).
    /// </summary>
    public const byte MaxDistinctorWithArchetypes = 0x1f;

    private const int FlagShift = 1;
    private const ushort FlagMask = 0x07fe;
    private const int DistinctorShiftWithoutArchetypes = 1;
    private const int DistinctorShiftWithArchetypes = 11;

    private readonly ushort value;

    /// <summary>
    /// The default constructor for a new trait object. This takes the raw value as it is stored; prefer
    /// <see cref="Create(ushort)"/> and <see cref="Create(TraitArchetype, byte)"/> when building a trait, because they check the layout.
    /// </summary>
    /// <param name="value">A short integer.</param>
    public Trait(ushort value)
    {
        this.value = value;
    }

    /// <summary>
    /// The raw value of the trait, as it is stored.
    /// </summary>
    public ushort Value => value;

    /// <summary>
    /// Whether the trait is marked as belonging to trait archetypes.
    /// </summary>
    public bool HasArchetypes => (value & ArchetypeMarker) != 0;

    /// <summary>
    /// Whether the value follows the layout: a trait marked as having archetypes must name at least one.
    /// </summary>
    public bool IsValid => !HasArchetypes || (value & FlagMask) != 0;

    /// <summary>
    /// The trait archetypes this trait belongs to, or an empty set if it belongs to none.
    /// </summary>
    public TraitArchetype Archetypes => HasArchetypes ? new TraitArchetype((ushort)((value & FlagMask) >> FlagShift)) : default;

    /// <summary>
    /// The distinctor: the part of the value that tells this trait apart from the others with the same archetypes.
    /// </summary>
    public ushort Distinctor => (ushort)(value >> (HasArchetypes ? DistinctorShiftWithArchetypes : DistinctorShiftWithoutArchetypes));

    /// <summary>
    /// Creates a trait that belongs to no trait archetype.
    /// </summary>
    /// <param name="distinctor">Which trait it is, from 0 to <see cref="MaxDistinctorWithoutArchetypes"/>. It is stored shifted up one bit, so the value is even.</param>
    /// <returns>The trait.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="distinctor"/> needs more than 15 bits.</exception>
    public static Trait Create(ushort distinctor)
    {
        if (distinctor > MaxDistinctorWithoutArchetypes)
        {
            throw new ArgumentOutOfRangeException(nameof(distinctor), distinctor, $"A trait without archetypes has a distinctor of at most {MaxDistinctorWithoutArchetypes}.");
        }

        return new Trait((ushort)(distinctor << DistinctorShiftWithoutArchetypes));
    }

    /// <summary>
    /// Creates a trait that belongs to one or more trait archetypes.
    /// </summary>
    /// <param name="archetypes">Every archetype the trait belongs to. It must name at least one, and only archetypes that exist.</param>
    /// <param name="distinctor">Tells the trait apart from the others in exactly the same archetypes, from 0 to <see cref="MaxDistinctorWithArchetypes"/>.</param>
    /// <returns>The trait.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="archetypes"/> is empty or has an unknown archetype, or <paramref name="distinctor"/> needs more than 5 bits.</exception>
    public static Trait Create(TraitArchetype archetypes, byte distinctor)
    {
        if (!archetypes.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(archetypes), archetypes, $"A trait with archetypes needs at least one, using only the {TraitArchetype.FlagCount} flags.");
        }

        if (distinctor > MaxDistinctorWithArchetypes)
        {
            throw new ArgumentOutOfRangeException(nameof(distinctor), distinctor, $"A trait with archetypes has a distinctor of at most {MaxDistinctorWithArchetypes}.");
        }

        return new Trait((ushort)((distinctor << DistinctorShiftWithArchetypes) | (archetypes.Flags << FlagShift) | ArchetypeMarker));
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
    /// Verifies if the trait belongs to a trait archetype.
    /// </summary>
    /// <param name="traitArchetype">The archetypes to check. More than one flag means the trait must be in all of them.</param>
    /// <returns>
    /// <see langword="true"/> if the trait has archetypes and every archetype in <paramref name="traitArchetype"/> is one of them.
    /// A trait without archetypes, and an empty <paramref name="traitArchetype"/>, never match.
    /// </returns>
    public bool IsArchetype(TraitArchetype traitArchetype)
    {
        return Archetypes.ContainsAll(traitArchetype);
    }
}
