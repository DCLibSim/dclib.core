#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Denotes that an ability *is* a particular keyword.
/// A keyword of this type should always be the same ability.
/// </summary>
/// <remarks>
/// This enumeration is not used for anything besides categorisation,
/// for the purposes of other effects checking if a card has a keyword.
/// It is non-functional.
/// </remarks>
public enum AbilityKeyword : uint
{
    None = 0,
    Blocker = 1,
    SecurityAttack = 2,
    Piercing = 3,
    Jamming = 4,
    Digisorption = 5,
    Reboot = 6,
    DeDigivolve = 7,
    Retaliation = 8,
    Rush = 9,
    Decoy = 10,
    ArmorPurge = 11,
    MaterialSave = 12,
    Evade = 13,
    Raid = 14,
    Alliance = 15,
    Barrier = 16,
    Fortitude = 17,
    Partition = 18,
    Collision = 19,
    Scapegoat = 20,
    Vortex = 21,
    Overclock = 22,
    Iceclad = 23,
    Decode = 24,
    Fragment = 25,
    Execute = 26
}
