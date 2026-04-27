namespace DCLib.Core.Rules.Abstractions.Models;

using DCLib.Core.Data.Wrappers;

/// <summary>
/// A value-type object representing a game character identifier.
/// </summary>
public readonly struct GameCharacterId : IValueWrapper<GameCharacterId>
{
    private readonly Guid cardId;

    /// <summary>
    /// A default constructor for a new game character identifier.
    /// </summary>
    public GameCharacterId()
    {
        cardId = Guid.NewGuid();
    }

    /// <summary>
    /// A constructor for a new game character identifier.
    /// </summary>
    /// <param name="guid">The value to provide the game character identifier.</param>
    public GameCharacterId(Guid guid)
    {
        cardId = guid;
    }

    /// <inheritdoc/>
    public int CompareTo(GameCharacterId other)
    {
        return this.cardId.CompareTo(other.cardId);
    }

    /// <inheritdoc/>
    public bool Equals(GameCharacterId other)
    {
        return cardId == other.cardId;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is GameCharacterId other && Equals(other);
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
    /// An implicit conversion for creating a new game character identifier.
    /// </summary>
    /// <param name="value">The value to provide the <see cref="GameCharacterId"/>.</param>
    /// <returns>The new <see cref="GameCharacterId"/>.</returns>
    public static implicit operator GameCharacterId(Guid value) => new(value);

    /// <summary>
    /// An explicit conversion from a game character identifier to a Guid.
    /// </summary>
    /// <param name="value">The <see cref="GameCharacterId"/>.</param>
    /// <returns>The value of the <see cref="GameCharacterId"/>.</returns>
    public static explicit operator Guid(GameCharacterId value) => value.cardId;

    /// <summary>
    /// An equivalency check between two game character identifiers.
    /// </summary>
    /// <param name="left">The first <see cref="GameCharacterId"/>.</param>
    /// <param name="right">The second <see cref="GameCharacterId"/>.</param>
    /// <returns>If the two <see cref="GameCharacterId"/> are equal.</returns>
    public static bool operator ==(GameCharacterId left, GameCharacterId right) => left.Equals(right);
    
    /// <summary>
    /// A non-equivalency check between two game character identifiers.
    /// </summary>
    /// <param name="left">The first <see cref="GameCharacterId"/>.</param>
    /// <param name="right">The second <see cref="GameCharacterId"/>.</param>
    /// <returns>If the two <see cref="GameCharacterId"/> are not equal.</returns>
    public static bool operator !=(GameCharacterId left, GameCharacterId right) => !left.Equals(right);
}