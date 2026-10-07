namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Extra metadata for an Event that details why it happened.
/// </summary>
[Flags]
public enum Reason : ulong
{
    /// <summary>
    /// No reason.
    /// </summary>
    None = 0,
    /// <summary>
    /// Something was caused by an effect.
    /// </summary>
    Effect = 1 << 0,
    /// <summary>
    /// Something was caused by a rule.
    /// </summary>
    Rule = 1 << 1,
    /// <summary>
    /// Something was caused by specifically deletion.
    /// </summary>
    Deleted = 1 << 2,
    /// <summary>
    /// Something was caused by specifically battle.
    /// </summary>
    Battle = 1 << 5,
    /// <summary>
    /// Something was caused by specifically a battle overriden by Iceclad.
    /// </summary>
    Iceclad = (1 << 6) | Reason.Battle,
    /// <summary>
    /// Something was caused by digivolving.
    /// </summary>
    Digivolve =  1 << 10,
    /// <summary>
    /// Something was caused by a normal digivolution, not any of the below digivolution types.
    /// </summary>
    NormalDigivolve = (1 << 11) | Reason.Digivolve,
    /// <summary>
    /// Something was caused by specifically DNA Digivolution (Jogress Evolution).
    /// </summary>
    DnaDigivolve = (1 << 12) | Reason.Digivolve,
    /// <summary>
    /// Something was caused by specifically Burst Digivolution.
    /// </summary>
    BurstDigivolve = (1 << 13) | Reason.Digivolve,
    /// <summary>
    /// Something was caused by specifically App Fusion.
    /// </summary>
    AppFuse = (1 << 14) | Reason.Digivolve,
}
