namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Declares an attack as an effect does, on a character or on the opposing player.
    /// </summary>
    /// <remarks>
    /// The attacker is suspended to pay for the attack and the attack declaration is triggered. The attack itself is then carried out by
    /// the game loop, after the effect that declared it has finished.
    /// </remarks>
    /// <param name="attacker">The character that attacks. It must be a Digimon of the turn player that can suspend.</param>
    /// <param name="target">The suspended Digimon to attack. <c>null</c> attacks the opposing player.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing if the attack was declared. It is not when another attack is in progress or the attack is not allowed.</returns>
    public Task<bool> DeclareAttack(GameCharacterId attacker, GameCharacterId? target = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies &lt;Piercing&gt; to the attack in progress, so that it performs its security check before the attack ends.
    /// </summary>
    /// <remarks>
    /// An attack has &lt;Piercing&gt; applied at most once, however many effects apply it.
    /// </remarks>
    /// <returns><c>true</c> if this call applied it; <c>false</c> if there is no attack in progress or it was already applied.</returns>
    public bool EnablePiercing();
}