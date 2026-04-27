namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines a Digimon card that the player can digivolve into.
/// </summary>
/// <param name="GameCardId"></param>
public sealed record DigivolveCardAction(GameCardId GameCardId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Digivolve;

    /// <summary>
    /// The Digimon card that the player can digivolve into.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) GameCardId;
}
