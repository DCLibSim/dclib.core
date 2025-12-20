namespace DCLib.Core.Data.Types;

using System;
using DCLib.Core.Wrappers;

/// <summary>
/// A value type object representing a player.
/// </summary>
public readonly struct Player : IValueWrapper<Player>
{
    private readonly byte value = 0;

    /// <summary>
    /// A constructor for the player value-type.
    /// </summary>
    /// <param name="value">The player.</param>
    public Player(byte value)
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
        throw new NotImplementedException();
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
    /// An implicit conversion from a byte to a Player.
    /// </summary>
    /// <param name="value">The player (0 or 1).</param>
    /// <returns>A new player object.</returns>
    public static implicit operator Player(byte value) => new(value);
}
