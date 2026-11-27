namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Which way up a card is placed when it moves to a zone. This is separate from a card being revealed.
/// <see cref="Default"/> is for the atomic actions (<c>MoveZoneService</c>). The public services and Lua take a nullable value instead,
/// where <c>null</c> (nil in Lua) means the zone's default.
/// </summary>
public enum CardFacing
{
    /// <summary>
    /// The default of the zone the card moves to: face-up in the trash and on the field, face-down in the deck, hand and security.
    /// See <see cref="LocationExtensions.GetDefaultFaceUp"/>.
    /// </summary>
    Default = 0,

    /// <summary>
    /// The card is placed face-up, whatever the zone's default is.
    /// </summary>
    FaceUp = 1,

    /// <summary>
    /// The card is placed face-down, whatever the zone's default is.
    /// </summary>
    FaceDown = 2,
}
