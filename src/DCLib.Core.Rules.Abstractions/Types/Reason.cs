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
    /// The action performed was 'paying' a memory cost.
    /// </summary>
    Cost = 1 << 3,
    /// <summary>
    /// The action performed was gaining memory.
    /// </summary>
    Gain = 1 << 4,
    /// <summary>
    /// The action performed was losing memory.
    /// </summary>
    Lose = 1 << 5,
    /// <summary>
    /// An action performed by blocking during an attack.
    /// </summary>
    Block = 1 << 6,
    /// <summary>
    /// A character is unsuspended because of the unsuspend phase, rather than just during it.
    /// </summary>
    UnsuspendPhase = 1 << 7,
    /// <summary>
    /// Something was caused by specifically battle.
    /// </summary>
    Battle = 1 << 10,
    /// <summary>
    /// Something was caused by specifically a battle overriden by Iceclad.
    /// </summary>
    Iceclad = (1 << 11) | Reason.Battle,
    /// <summary>
    /// Something was caused by digivolving.
    /// </summary>
    Digivolve =  1 << 15,
    /// <summary>
    /// Something was caused by a normal digivolution, not any of the below digivolution types.
    /// </summary>
    NormalDigivolve = (1 << 16) | Reason.Digivolve,
    /// <summary>
    /// Something was caused by specifically DNA Digivolution (Jogress Evolution).
    /// </summary>
    DnaDigivolve = (1 << 17) | Reason.Digivolve,
    /// <summary>
    /// Something was caused by specifically Burst Digivolution.
    /// </summary>
    BurstDigivolve = (1 << 18) | Reason.Digivolve,
    /// <summary>
    /// Something was caused by specifically App Fusion.
    /// </summary>
    AppFuse = (1 << 19) | Reason.Digivolve,
}
