namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

/// <summary>
/// An action for the player to pass their turn, setting their memory to -3.
/// </summary>
public class PassTurnAction : IGameStateAction
{
    /// <inheritdoc />
    public GameStateActionType ActionType { get; } = GameStateActionType.PassTurn;

    /// <summary>
    /// An always empty identifier.
    /// </summary>
    public Guid Identifier { get; } = Guid.Empty;

    /// <summary>
    /// An always null identifier.
    /// </summary>
    public Guid? SecondaryTarget { get; } = null;
}