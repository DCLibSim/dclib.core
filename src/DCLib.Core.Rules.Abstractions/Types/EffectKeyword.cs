#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Denotes that an ability performs a particular keyword.
/// These keywords represent various effects an ability can have.
/// </summary>
/// <remarks>
/// This enumeration is used for categorisation purposes, allowing other effects
/// to check if a card has specific effect keywords.
/// It is non-functional.
/// </remarks>
[Flags]
public enum EffectKeyword : uint
{
    None = 0,
    Recover = 1 << 0,
    Draw = 1 << 1,
    DigiBurst = 1 << 2,
    Blitz = 1 << 3,
    Delay = 1 << 4,
    Save = 1 << 5,
    BlastDigivolve = 1 << 6,
    MindLink = 1 << 7,
    BlastDNADigivolve = 1 << 8,
    DigiXros = 1 << 9,
}