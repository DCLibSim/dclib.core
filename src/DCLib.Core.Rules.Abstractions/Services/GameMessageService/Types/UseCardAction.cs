namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines an option card that the player can use.
/// </summary>
/// <param name="GameCardId">The option card that the player can use.</param>
public sealed record UseCardAction(GameCardId GameCardId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Use;

    /// <summary>
    /// The option card the player can use.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) GameCardId;

    /// <summary>
    /// Not applicable. Always null.
    /// </summary>
    public Guid? SecondaryTarget => null;
}
