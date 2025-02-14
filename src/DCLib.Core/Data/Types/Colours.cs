namespace DCLib.Core.Data.Types;

[Flags]
public enum Colour
{
    None = 0,
    Red = 1 << 0,
    Blue = 1 << 1,
    Yellow = 1 << 2,
    Green = 1 << 3,
    Purple = 1 << 4,
    Black = 1 << 5,
    White = 1 << 6
}