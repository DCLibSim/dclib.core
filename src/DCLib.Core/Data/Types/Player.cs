namespace DCLib.Core.Data.Types;

using System;
using DCLib.Core.Wrappers;

public readonly struct Player : IValueWrapper<Player>
{
    private readonly byte value = 0;

    public Player(byte value)
    {
        this.value = value;
    }

    public int CompareTo(Player other)
    {
        return this.value.CompareTo(other.value);
    }

    public bool Equals(Player other)
    {
        return this.value == other.value;
    }

    public override bool Equals(object? obj)
    {
        if (obj is Player player)
        {
            return Equals(player);
        }

        return false;
    }

    public override int GetHashCode()
    {
        throw new NotImplementedException();
    }

    public static bool operator ==(Player left, Player right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Player left, Player right)
    {
        return !(left == right);
    }

    public static bool operator <(Player left, Player right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(Player left, Player right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(Player left, Player right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(Player left, Player right)
    {
        return left.CompareTo(right) >= 0;
    }

    public static implicit operator Player(byte value) => new(value);
}
