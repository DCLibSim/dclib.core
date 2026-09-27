namespace DCLib.Core.Rules.Abstractions.Models;

using Data.Wrappers;

/// <summary>
/// A value-type object representing a game card's identifier in a specific zone.
/// </summary>
public readonly struct CardFieldId : IValueWrapper<CardFieldId>
{
    private readonly Guid cardId;

    /// <summary>
    /// Default constructor for a new game card identifier.
    /// </summary>
    public CardFieldId()
    {
        cardId = Guid.NewGuid();
    }

    /// <summary>
    /// A constructor for a new game card identifier.
    /// </summary>
    /// <param name="guid">A unique identifier to use as its value.</param>
    public CardFieldId(Guid guid)
    {
        cardId = guid;
    }

    /// <inheritdoc/>
    public int CompareTo(CardFieldId other)
    {
        return this.cardId.CompareTo(other.cardId);
    }

    /// <inheritdoc/>
    public bool Equals(CardFieldId other)
    {
        return cardId == other.cardId;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is CardFieldId other && Equals(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return cardId.GetHashCode();
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return cardId.ToString();
    }

    /// <summary>
    /// An implicit conversion from a Guid to a GameCardId.
    /// </summary>
    /// <param name="value">The <see cref="Guid"/> to convert to a <see cref="GameCardId"/>.</param>
    /// <returns>A new game card identifier.</returns>
    public static implicit operator CardFieldId(Guid value) => new(value);

    /// <summary>
    /// An explicit conversion from a <see cref="GameCardId"/> to a <see cref="Guid"/>.
    /// </summary>
    /// <param name="value">The <see cref="GameCardId"/> to get the value of.</param>
    /// <returns>The value of the <see cref="GameCardId"/>.</returns>
    public static explicit operator Guid(CardFieldId value) => value.cardId;

    /// <summary>
    /// An equivalency operator check.
    /// </summary>
    /// <param name="left">The first <see cref="GameCardId"/> to compare.</param>
    /// <param name="right">The second <see cref="GameCardId"/> to compare.</param>
    /// <returns>If the two <see cref="GameCardId"/> are equal.</returns>
    public static bool operator ==(CardFieldId left, CardFieldId right) => left.Equals(right);

    /// <summary>
    /// A non-equivalency operator check.
    /// </summary>
    /// <param name="left">The first <see cref="GameCardId"/> to compare.</param>
    /// <param name="right">The second <see cref="GameCardId"/> to compare.</param>
    /// <returns>If the two <see cref="GameCardId"/> are not equal.</returns>
    public static bool operator !=(CardFieldId left, CardFieldId right) => !left.Equals(right);
}