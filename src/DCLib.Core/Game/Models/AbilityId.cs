namespace DCLib.Core.Game.Models;

using System;
using DCLib.Core.Wrappers;

public readonly struct AbilityId : IValueWrapper<AbilityId>
{
    private readonly Guid cardId;

    public AbilityId()
    {
        cardId = Guid.NewGuid();
    }

    public AbilityId(Guid guid)
    {
        cardId = guid;
    }

    public int CompareTo(AbilityId other)
    {
        return this.cardId.CompareTo(other.cardId);
    }

    public bool Equals(AbilityId other)
    {
        return cardId == other.cardId;
    }

    public override bool Equals(object? obj)
    {
        return obj is AbilityId other && Equals(other);
    }

    public override int GetHashCode()
    {
        return cardId.GetHashCode();
    }

    public Guid ToGuid()
    {
        return this.cardId;
    }

    public override string ToString()
    {
        return cardId.ToString();
    }

    public static implicit operator AbilityId(Guid value) => new(value);

    public static explicit operator Guid(AbilityId value) => value.cardId;

    public static bool operator ==(AbilityId left, AbilityId right) => left.Equals(right);

    public static bool operator !=(AbilityId left, AbilityId right) => !left.Equals(right);
}
