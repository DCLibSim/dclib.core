namespace DCLib.Core.Data.Types;

[Flags]
public enum CardTypes
{
    Unknown = 0,
    DigiEgg = 1 << 0,
    Digimon = 1 << 1,
    Tamer = 1 << 2,
    Option = 1 << 3,
    Token = 1 << 4
}