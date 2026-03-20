namespace DCLib.Core.Interfaces.GameMessageService.Types;

using DCLib.Core.Game.Models;

/// <summary>
/// An action that defines an Ability that the player can activate in an open game state.
/// </summary>
/// <param name="AbilityId">The ability that the player can activate.</param>
public sealed record ActivateAbilityAction(AbilityId AbilityId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Digivolve;

    /// <summary>
    /// The Ability that the player can activate in an open game state.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) AbilityId;
}
