using DCLib.Core.Data.Types;

/// <summary>
/// A JSON response object used to send data back to the game message service.
/// </summary>
public record MessageCardData
{
    /// <summary>
    /// The unique identifier of the card as part of the game.
    /// </summary>
    public required Guid FieldIdentifier { get; init; }

    /// <summary>
    /// The player that currently controls the card.
    /// </summary>
    public required Player Controller { get; init; }

    /// <summary>
    /// The player that originally owned the card.
    /// </summary>
    public required Player Owner { get; init; }

    /// <summary>
    /// The location of the card on the game field currently.
    /// </summary>
    public required Location CardLocation { get; init; }

    /// <summary>
    /// Whether the card is face-up on the field.
    /// </summary>
    public required bool IsFaceup { get; init; }

    /// <summary>
    /// If the card is turned horizontally.
    /// </summary>
    public required bool IsSuspended { get; init; }
}