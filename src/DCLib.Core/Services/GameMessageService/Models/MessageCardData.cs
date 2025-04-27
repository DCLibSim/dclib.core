using DCLib.Core.Data.Types;


/// <summary>
/// A JSON response object used to send data back to the game message service.
/// </summary>
public record MessageCardData
{
    public required Guid FieldIdentifier { get; init; }

    public required Player Controller { get; init; }

    public required Player Owner { get; init; }

    public required Location CardLocation { get; init; }

    public required bool IsFaceup { get; init; }

    public required bool IsSuspended { get; init; }
}