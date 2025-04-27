namespace DCLib.Core.Data.Types;

[Flags]
public enum Location
{
    Unknown = 0,
    Revealed = 1,
    Deck = 1 << 1,
    DigiEggDeck = 1 << 2,
    Hand = 1 << 3,
    BreedingArea = 1 << 4,
    BattleArea = 1 << 5,
    Security = 1 << 6,
    Trash = 1 << 7
}
