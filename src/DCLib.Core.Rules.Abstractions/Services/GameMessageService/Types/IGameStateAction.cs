namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
/// <summary>
/// An interface representing a possible game state action the player could take in an
/// open game state.
/// </summary>
public interface IGameStateAction
{
    /// <summary>
    /// The type of action the player can make.
    /// </summary>
    public GameStateActionType ActionType { get; }

    /// <summary>
    /// The unique identifier that the player can act on it against.
    /// </summary>
    public Guid Identifier { get; }

    /// <summary>
    /// A secondary unique identifier that the player can act against.
    /// </summary>
    public Guid? SecondaryTarget { get; }
}
