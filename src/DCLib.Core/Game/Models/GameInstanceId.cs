namespace DCLib.Core.Game.Models;

using DCLib.Core.Wrappers;

public readonly struct GameInstanceId : IValueWrapper<GameInstanceId>
{
    private readonly Guid cardId;

    public GameInstanceId()
    {
        cardId = Guid.NewGuid();
    }

    public GameInstanceId(Guid guid)
    {
        cardId = guid;
    }

    public int CompareTo(GameInstanceId other)
    {
        return this.cardId.CompareTo(other.cardId);
    }

    public bool Equals(GameInstanceId other)
    {
        return cardId == other.cardId;
    }

    public override bool Equals(object? obj)
    {
        return obj is GameInstanceId other && Equals(other);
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

    public static implicit operator GameInstanceId(Guid value) => new(value);

    public static explicit operator Guid(GameInstanceId value) => value.cardId;

    public static bool operator ==(GameInstanceId left, GameInstanceId right) => left.Equals(right);

    public static bool operator !=(GameInstanceId left, GameInstanceId right) => !left.Equals(right);
}