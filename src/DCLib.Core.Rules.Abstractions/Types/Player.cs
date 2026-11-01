namespace DCLib.Core.Rules.Abstractions.Types;

using DCLib.Core.Data.Wrappers;

/// <summary>
/// A value type object representing a player.
/// </summary>
/// <remarks>
/// 0/false represents the player that started the game.
/// 1/true represents that player's opponent.
/// </remarks>
public readonly struct Player : IValueWrapper<Player>
{
    private readonly bool value = false;

    /// <summary>
    /// A constructor for the player value-type.
    /// </summary>
    /// <param name="value">The player.</param>
    public Player(byte value)
    {
        this.value = value switch
        {
            0 => false,
            1 => true,
            _ => throw new InvalidCastException("A player can only be listed as the turn player or the opponent."),
        };
    }

    /// <summary>
    /// A constructor for the player value-type.
    /// </summary>
    /// <param name="value">The player.</param>
    private Player(bool value)
    {
        this.value = value;
    }

    /// <inheritdoc/>
    public int CompareTo(Player other)
    {
        return this.value.CompareTo(other.value);
    }

    /// <inheritdoc/>
    public bool Equals(Player other)
    {
        return this.value == other.value;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        if (obj is Player player)
        {
            return Equals(player);
        }

        return false;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return this.value.GetHashCode();
    }

    /// <summary>
    /// An implicit equivalency operator check.
    /// </summary>
    /// <param name="left">The first player object to compare to.</param>
    /// <param name="right">The second player object to compare to.</param>
    /// <returns>If the two player objects are equivalent.</returns>
    public static bool operator ==(Player left, Player right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// An implicit non-equivalency operator check.
    /// </summary>
    /// <param name="left">The first player object to compare to.</param>
    /// <param name="right">The second player object to compare to.</param>
    /// <returns>If the two player objects are not equivalent.</returns>
    public static bool operator !=(Player left, Player right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Gets the other player inverse of this one.
    /// </summary>
    /// <param name="player">The player to invert.</param>
    /// <returns>The other player that is not <paramref name="player"/></returns>
    public static Player InvertPlayer(Player player)
    {
        return new Player(!player.value);
    }

    /// <summary>
    /// An implicit conversion from a byte to a Player.
    /// </summary>
    /// <param name="value">The player (0 or 1).</param>
    /// <returns>A new player object.</returns>
    public static implicit operator Player(byte value) => new(value);

    /// <summary>
    /// An explicit conversion from a Player to a boolean.
    /// </summary>
    /// <param name="player">The player (0 or 1).</param>
    /// <returns>A boolean object.</returns>
    public static explicit operator bool(Player player) => player.value;

    /// <summary>
    /// An explicit conversion from a Player to an integer.
    /// </summary>
    /// <param name="player">The player (0 or 1)</param>
    /// <returns>An int object.</returns>
    public static explicit operator int(Player player) => player.value ? 1 : 0;
}
