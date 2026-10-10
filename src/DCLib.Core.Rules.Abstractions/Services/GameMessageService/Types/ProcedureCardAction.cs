namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// An action that defines a procedure that can be applied from a card to a character.
/// </summary>
/// <param name="ProcedureAbilityId">The ability whose procedure is being activated.</param>
/// <param name="GameCharacterId">The character that will be digivolved from.</param>
public sealed record ProcedureCardAction(AbilityId ProcedureAbilityId, GameCharacterId? GameCharacterId) : IGameStateAction
{
    /// <inheritdoc/>
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Procedure;

    /// <summary>
    /// The Digimon card that the player is performing the action from.
    /// </summary>
    public Guid Identifier { get; init; } = (Guid) ProcedureAbilityId;

    /// <summary>
    /// The Digimon or Tamer character that the <see cref="Identifier"/> card can target with the procedure onto.
    /// </summary>
    public Guid? SecondaryTarget { get; } = (Guid?) GameCharacterId;
}
