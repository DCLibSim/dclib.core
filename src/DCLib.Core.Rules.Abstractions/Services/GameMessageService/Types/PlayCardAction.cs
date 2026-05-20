namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines a Digimon or Tamer card that the player can play.
/// </summary>
/// <param name="GameCardId">The Digimon or Tamer card that the player can play.</param>
public sealed record PlayCardAction(GameCardId GameCardId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Play;

    /// <summary>
    /// The Digimon or Tamer card the player can play.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) GameCardId;

    /// <summary>
    /// Not applicable. Always null.
    /// </summary>
    public Guid? SecondaryTarget => null;
}
