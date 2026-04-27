namespace DCLib.Core.Data.Types;

/// <summary>
/// The available card types for a card.
/// </summary>
[Flags]
public enum CardTypes
{
    /// <summary>
    /// A card with no known card types.
    /// It is a default value, should not actually be used.
    /// </summary>
    Unknown = 0,
    /// <summary>
    /// A Digi-Egg card.
    /// </summary>
    DigiEgg = 1 << 0,
    /// <summary>
    /// A Digimon card.
    /// </summary>
    Digimon = 1 << 1,
    /// <summary>
    /// A Tamer card.
    /// </summary>
    Tamer = 1 << 2,
    /// <summary>
    /// An Option card.
    /// </summary>
    Option = 1 << 3,
    /// <summary>
    /// A Token card.
    /// </summary>
    Token = 1 << 4
}