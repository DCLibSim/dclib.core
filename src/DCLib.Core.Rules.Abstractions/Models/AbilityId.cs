namespace DCLib.Core.Rules.Abstractions.Models;

using System;
using DCLib.Core.Data.Wrappers;

/// <summary>
/// A value type object for an ability identifier.
/// </summary>
public readonly struct AbilityId : IValueWrapper<AbilityId>
{
    private readonly Guid abilityId;

    /// <summary>
    /// The default constructor for a new ability identifier.
    /// </summary>
    public AbilityId()
    {
        abilityId = Guid.NewGuid();
    }

    /// <summary>
    /// A constructor for a new ability identifier.
    /// </summary>
    /// <param name="guid">The guid to utilise for the ability identifier.</param>
    public AbilityId(Guid guid)
    {
        abilityId = guid;
    }

    /// <inheritdoc/>
    public int CompareTo(AbilityId other)
    {
        return this.abilityId.CompareTo(other.abilityId);
    }

    /// <inheritdoc/>
    public bool Equals(AbilityId other)
    {
        return abilityId == other.abilityId;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is AbilityId other && Equals(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return abilityId.GetHashCode();
    }

    /// <inheritdoc/>
    public Guid ToGuid()
    {
        return this.abilityId;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return abilityId.ToString();
    }

    /// <summary>
    /// An implicit conversion from a Guid to an AbilityId.
    /// </summary>
    /// <param name="value">The guid identifier.</param>
    /// <returns>A new <see cref="AbilityId"/>.</returns>
    public static implicit operator AbilityId(Guid value) => new(value);

    /// <summary>
    /// An explicit conversion from an AbilityId to a Guid.
    /// </summary>
    /// <param name="value">The <see cref="AbilityId"/> to convert.</param>
    /// <returns>The value of the AbilityId.</returns>
    public static explicit operator Guid(AbilityId value) => value.abilityId;

    /// <summary>
    /// An equivalency check between two ability identifiers.
    /// </summary>
    /// <param name="left">The first ability identifier to check.</param>
    /// <param name="right">The second ability identifier to check.</param>
    /// <returns>If the two ability identifiers are equal.</returns>
    public static bool operator ==(AbilityId left, AbilityId right) => left.Equals(right);

    /// <summary>
    /// A non-equivalency check between two ability identifiers.
    /// </summary>
    /// <param name="left">The first ability identifier to check.</param>
    /// <param name="right">The second ability identifier to check.</param>
    /// <returns>If the two ability identifiers are not equal.</returns>
    public static bool operator !=(AbilityId left, AbilityId right) => !left.Equals(right);
}
