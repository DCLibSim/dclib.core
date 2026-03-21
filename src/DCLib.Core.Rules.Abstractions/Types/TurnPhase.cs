namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// The phase of the turn that it currently is.
/// </summary>
public enum TurnPhase
{
    /// <summary>
    /// Not officially a phase.
    /// </summary>
    /// <remarks>
    /// Should be bundled into the unsuspend phase, but is separate because we need to differentiate
    /// effects that prevent unsuspending during the unsuspend phase.
    /// </remarks>
    StartOfTurn = 0,
    /// <summary>
    /// The unsuspend phase.
    /// </summary>
    /// <remarks>
    /// Unsuspends all Digimon and Tamers during this Phase.
    /// </remarks>
    Unsuspend = 1,
    /// <summary>
    /// The draw phase. 
    /// </summary>
    /// <remarks>
    /// The turn player draws a card during this phase.
    /// </remarks>
    Draw = 2,
    /// <summary>
    /// The breeding phase.
    /// </summary>
    /// <remarks>
    /// The turn player chooses whether to hatch or move out of the breeding area in this phase.</remarks>
    Breeding = 3,
    /// <summary>
    /// The main phase.
    /// </summary>
    /// <remarks>
    /// This is where all actions occur.</remarks>
    Main = 4,
}