namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines an Ability that the player can activate in an open game state (Main Phase).
/// </summary>
/// <param name="AbilityId">The ability that the player can activate.</param>
public sealed record ManualAbilityAction(AbilityId AbilityId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Procedure;

    /// <summary>
    /// The Ability that the player can activate in an open game state.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) AbilityId;

    /// <summary>
    /// Not applicable. Always null.
    /// </summary>
    public Guid? SecondaryTarget => null;
}
