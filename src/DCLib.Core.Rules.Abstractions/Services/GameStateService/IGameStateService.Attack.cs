namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Models;

public partial interface IGameStateService
{
    public bool DeclareAttack(GameCharacter gameCharacter, );

    /// <summary>
    /// Applies &lt;Piercing&gt; to the attack in progress, so that it performs its security check before the attack ends.
    /// </summary>
    /// <remarks>
    /// An attack has &lt;Piercing&gt; applied at most once, however many effects apply it.
    /// </remarks>
    /// <returns><c>true</c> if this call applied it; <c>false</c> if there is no attack in progress or it was already applied.</returns>
    public bool EnablePiercing();
}