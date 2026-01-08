namespace DCLib.Core.Interfaces.GameMessageService.Types;
/// <summary>
/// An interface representing a possible game state action the player could take.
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
}
