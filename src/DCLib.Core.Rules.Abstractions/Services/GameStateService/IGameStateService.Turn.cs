namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Gets the character that is making the attack that is currently in progress.
    /// </summary>
    /// <remarks>
    /// It is the same character from the declaration of the attack until the attack is cleaned up, so an effect that triggers on being blocked,
    /// or on a security check, can tell which of its player's Digimon is attacking.
    /// </remarks>
    /// <returns>The attacking character, or <c>null</c> if no attack is in progress.</returns>
    public GameCharacterId? GetAttackingCharacter();
    
    /// <summary>
    /// Gets the current turn phase.
    /// </summary>
    /// <returns>The phase of the current turn.</returns>
    public TurnPhase GetTurnPhase();

    /// <summary>
    /// Gets the player whose turn it is. This is what "[Your Turn]" and "[Opponent's Turn]" effects compare against.
    /// </summary>
    /// <returns>The turn player.</returns>
    public Player GetTurnPlayer();
}