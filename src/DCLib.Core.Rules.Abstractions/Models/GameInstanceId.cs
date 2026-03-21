namespace DCLib.Core.Rules.Abstractions.Models;

using DCLib.Core.Data.Wrappers;

/// <summary>
/// A value-type object representing a game instance identifier.
/// </summary>
public readonly struct GameInstanceId : IValueWrapper<GameInstanceId>
{
    private readonly Guid cardId;

    /// <summary>
    /// A default constructor for a new game instance identifier.
    /// </summary>
    public GameInstanceId()
    {
        cardId = Guid.NewGuid();
    }

    /// <summary>
    /// A constructor for a new game instance identifier.
    /// </summary>
    /// <param name="guid">The value to provide the game instance identifier.</param>
    public GameInstanceId(Guid guid)
    {
        cardId = guid;
    }

    /// <inheritdoc/>
    public int CompareTo(GameInstanceId other)
    {
        return this.cardId.CompareTo(other.cardId);
    }

    /// <inheritdoc/>
    public bool Equals(GameInstanceId other)
    {
        return cardId == other.cardId;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is GameInstanceId other && Equals(other);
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
    /// An implicit conversion for creating a new game instance identifier.
    /// </summary>
    /// <param name="value">The value to provide the <see cref="GameInstanceId"/>.</param>
    /// <returns>The new <see cref="GameInstanceId"/>.</returns>
    public static implicit operator GameInstanceId(Guid value) => new(value);

    /// <summary>
    /// An explicit conversion from a game instance identifier to a Guid.
    /// </summary>
    /// <param name="value">The <see cref="GameInstanceId"/>.</param>
    /// <returns>The value of the <see cref="GameInstanceId"/>.</returns>
    public static explicit operator Guid(GameInstanceId value) => value.cardId;

    /// <summary>
    /// An equivalency check between two game instance identifiers.
    /// </summary>
    /// <param name="left">The first <see cref="GameInstanceId"/>.</param>
    /// <param name="right">The second <see cref="GameInstanceId"/>.</param>
    /// <returns>If the two <see cref="GameInstanceId"/> are equal.</returns>
    public static bool operator ==(GameInstanceId left, GameInstanceId right) => left.Equals(right);
    
    /// <summary>
    /// A non-equivalency check between two game instance identifiers.
    /// </summary>
    /// <param name="left">The first <see cref="GameInstanceId"/>.</param>
    /// <param name="right">The second <see cref="GameInstanceId"/>.</param>
    /// <returns>If the two <see cref="GameInstanceId"/> are not equal.</returns>
    public static bool operator !=(GameInstanceId left, GameInstanceId right) => !left.Equals(right);
}