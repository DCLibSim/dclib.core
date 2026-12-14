namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Changes the target of the attack in progress to a character.
    /// </summary>
    /// <remarks>
    /// The effect names the target, so it does not have to be suspended.
    /// </remarks>
    /// <param name="target">A Digimon of the defending player in the battle area.</param>
    /// <returns><c>false</c> if there is no attack in progress, it is past its battle step, or this cannot become its target.</returns>
    public bool ChangeAttackTarget(GameCharacterId target);

    /// <summary>
    /// Changes the target of the attack in progress to the defending player.
    /// </summary>
    /// <param name="target">The defending player.</param>
    /// <returns><c>false</c> if there is no attack in progress, it is past its battle step, or this cannot become its target.</returns>
    public bool ChangeAttackTarget(Player target);
    
    /// <summary>
    /// Declares an attack on a character, as an effect does.
    /// </summary>
    /// <remarks>
    /// The attacker is suspended to pay for the attack and the attack declaration is triggered. The attack itself is then carried out by
    /// the game loop, after the effect that declared it has finished. The target is named by the effect, so it does not have to be suspended.
    /// </remarks>
    /// <param name="attacker">The character that attacks. It must be a Digimon of the turn player, in the battle area, that can suspend.</param>
    /// <param name="target">The opposing Digimon in the battle area to attack.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing if the attack was declared. It is not when another attack is in progress or the attack is not allowed.</returns>
    public Task<bool> DeclareAttack(GameCharacterId attacker, GameCharacterId target, CancellationToken cancellationToken = default);

    /// <summary>
    /// Declares an attack on a player, as an effect does.
    /// </summary>
    /// <param name="attacker">The character that attacks. It must be a Digimon of the turn player, in the battle area, that can suspend.</param>
    /// <param name="target">The opponent of the attacker's controller.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing if the attack was declared. It is not when another attack is in progress or the attack is not allowed.</returns>
    public Task<bool> DeclareAttack(GameCharacterId attacker, Player target, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies &lt;Piercing&gt; to the attack in progress, so that it performs its security check before the attack ends.
    /// </summary>
    /// <remarks>
    /// An attack has &lt;Piercing&gt; applied at most once, however many effects apply it.
    /// </remarks>
    /// <returns><c>true</c> if this call applied it; <c>false</c> if there is no attack in progress or it was already applied.</returns>
    public bool EnablePiercing();

    /// <summary>
    /// The character the attack in progress targets. <c>null</c> when it targets a player, or when no attack is in progress.
    /// </summary>
    public GameCharacterId? GetAttackTarget();

    /// <summary>
    /// Asks the attacker's controller what to attack, then declares that attack.
    /// </summary>
    /// <remarks>
    /// The player chooses through <c>IGameMessageService.ChooseOpenGameStateAction</c>, with one attack action for each legal target.
    /// When there is only one legal target it is attacked without asking.
    /// </remarks>
    /// <param name="attacker">The character that attacks. It must be a Digimon of the turn player, in the battle area, that can suspend.</param>
    /// <param name="filter">Which opposing Digimon the effect allows as a target, out of those that can be attacked. <c>null</c> allows any.</param>
    /// <param name="canTargetPlayer">Whether the opposing player can be chosen.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing if an attack was declared. It is not when there is no legal target or another attack is in progress.</returns>
    public Task<bool> SelectAndDeclareAttack(
        GameCharacterId attacker,
        Func<GameCharacterId, bool>? filter,
        bool canTargetPlayer,
        CancellationToken cancellationToken = default);
}