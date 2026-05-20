namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines a Digimon stack that the player can attack with.
/// </summary>
/// <param name="AttackerId">The Digimon stack that the player can attack with.</param>
/// <param name="AttackTargetId">The Digimon that is being attacked by <see cref="AttackerId"/>.</param>
public sealed record AttackAbilityAction(GameCharacterId AttackerId, GameCharacterId? AttackTargetId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Attack;

    /// <summary>
    /// The Digimon stack that the player can attack with.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) AttackerId;

    /// <summary>
    /// The Digimon that the player can attack using the Digimon <see cref="Identifier"/>.
    /// </summary>
    public Guid? SecondaryTarget { get; } = (Guid?) AttackTargetId;
}
