#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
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
    Field = BreedingArea | BattleArea,
    Instance = 1 << 6,
    DigivolutionCard = 1 << 7,
    LinkedCard = 1 << 8,
    Security = 1 << 9,
    Trash = 1 << 10,
    AllZones = (1 << 11) - 1,
}
