namespace DCLib.Core.Game.Models;

using System;
using DCLib.Core.Wrappers;

public readonly struct GameCardId : IValueWrapper<GameCardId>
{
    private readonly Guid cardId;

    public GameCardId()
    {
        cardId = Guid.NewGuid();
    }

    public GameCardId(Guid guid)
    {
        cardId = guid;
    }

    public int CompareTo(GameCardId other)
    {
        return this.cardId.CompareTo(other.cardId);
    }

    public bool Equals(GameCardId other)
    {
        return cardId == other.cardId;
    }

    public override bool Equals(object? obj)
    {
        return obj is GameCardId other && Equals(other);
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

    public static implicit operator GameCardId(Guid value) => new(value);

    public static explicit operator Guid(GameCardId value) => value.cardId;

    public static bool operator ==(GameCardId left, GameCardId right) => left.Equals(right);

    public static bool operator !=(GameCardId left, GameCardId right) => !left.Equals(right);
}
