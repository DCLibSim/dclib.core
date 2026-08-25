namespace DCLib.Core.Rules.Abstractions.Services.GameStateService.Types;

/// <summary>
/// Individual steps of the overall attack process to track what stage of the attack we are at.
/// </summary>
public enum AttackStep
{
    /// <summary>
    /// An attack has only just been declared, and effects need to resolve.
    /// </summary>
    Declaration = 0,
    /// <summary>
    /// Effects have resolved, and we need to trigger [Counter] effects.
    /// </summary>
    Counter = 1,
    /// <summary>
    /// The attacked player may choose a card with the ability to block.
    /// </summary>
    Blocker = 2,
    /// <summary>
    /// The attack targets between two characters have been finalised, and a battle should occur.
    /// </summary>
    Battle = 3,
    /// <summary>
    /// Check whether piercing has been triggered, and determine whether to move to the security step.
    /// </summary>
    PiercingCheck = 4,
    /// <summary>
    /// Perform security checks based on the Security Attack of the Digimon.
    /// </summary>
    RevealSecurity = 5,
    /// <summary>
    /// Performs a security battle, if the security check revealed a Digimon.
    /// </summary>
    SecurityBattle = 6,
    /// <summary>
    /// Proceeds to the end of the attack step after all security checks have concluded.
    /// </summary>
    SecurityChecksFinished = 7,
    /// <summary>
    /// An attack against the player has directly been performed. The attacking player wins the game.
    /// </summary>
    Player = 8,
    /// <summary>
    /// The attack has ended and [End of Attack] effects should trigger.
    /// </summary>
    EndOfAttack = 9,
    /// <summary>
    /// The attack has completed, including all effects have resolved. Clean up any "until end of attack" effects
    /// and any other necessary clean up to reset the game state for the next action.
    /// </summary>
    AttackCleanup = 10,
}
