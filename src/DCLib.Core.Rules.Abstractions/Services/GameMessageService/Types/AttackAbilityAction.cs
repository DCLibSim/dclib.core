namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines a Digimon stack that the player can attack with.
/// </summary>
/// <param name="CharacterId">The Digimon stack that the player can attack with.</param>
public sealed record AttackAbilityAction(GameCharacterId CharacterId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Attack;

    /// <summary>
    /// The Digimon stack that the player can attack with.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) CharacterId;
}
