namespace DCLib.Core.Rules.Abstractions.Delegates;

using Models;

/// <summary>
/// A calculation function for calculating an integer based on game state.
/// Also used by abilities that change memory costs, so that it can be used for pre-checking legality of an action.
/// </summary>
public delegate int ValueFunc(
    AbilityId ability);