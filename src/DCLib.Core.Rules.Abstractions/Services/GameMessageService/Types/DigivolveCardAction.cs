namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines a Digimon card that the player can digivolve into.
/// </summary>
/// <param name="GameCardId">The card that is being digivolved into.</param>
/// <param name="GameCharacterId">The character that will be digivolved from.</param>
public sealed record DigivolveCardAction(GameCardId GameCardId, GameCharacterId GameCharacterId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Digivolve;

    /// <summary>
    /// The Digimon card that the player can digivolve into.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) GameCardId;

    /// <summary>
    /// The Digimon or Tamer character that the <see cref="Identifier"/> card can digivolve onto.
    /// </summary>
    public Guid? SecondaryTarget { get; } = (Guid) GameCharacterId;
}
