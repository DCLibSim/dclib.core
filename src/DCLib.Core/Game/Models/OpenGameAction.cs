namespace DCLib.Core.Game.Models;

public sealed record OpenGameAction
{
    /// <summary>
    /// The action that the user can or will perform.
    /// </summary>
    public OpenGameActionType ActionType { get; init; }

    /// <summary>
    /// The card that this action is associated with.
    /// All actions are associated with a card but can be associated via its source as well.
    /// </summary>
    public GameCardId AssociatedCard { get; init; }
}