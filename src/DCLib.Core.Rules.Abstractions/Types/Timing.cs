#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Denotes that when an ability can be performed.
/// </summary>
/// <remarks>
/// This enumeration is non-functional, and is not used for any logic.
/// It is purely used for categorising whether an ability has one of these timings at the start of it.
/// </remarks>
public enum Timing : uint
{
    None = 0,
    OnPlay = 1,
    WhenDigivolve = 2,
    WhenAttacking = 3,
    EndOfAttack = 4,
    OnDeletion = 5,
    YourTurn = 6,
    OpponentTurn = 7,
    AllTurns = 8,
    StartOfYourTurn = 9,
    StartOfOpponentsTurn = 10,
    EndOfYourTurn = 11,
    EndOfOpponentsTurn = 12,
    EndOfAllTurns = 13,
    Security = 14,
    Main = 15,
    StartOfYourMainPhase = 16,
    StartOfOpponentsMainPhase = 17,
    StartOfAllMainPhase = 18,
    Counter = 19,
}
