namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Helpers for reading facts about a <see cref="Location"/>.
/// </summary>
public static class LocationExtensions
{
    /// <summary>
    /// Gets whether a card is face-up by default when it enters the zone of this location.
    /// <list type="bullet">
    /// <item><description>Face-up: the trash, and every part of the field (breeding area, battle area, the playing zone and the cards of a character).</description></item>
    /// <item><description>Face-down: the deck, the Digi-Egg deck, the hand and the security stack.</description></item>
    /// </list>
    /// This is separate from a card being revealed. A card keeps its default face-up state while it is revealed.
    /// </summary>
    /// <param name="location">The location a card is entering.</param>
    /// <returns>
    /// <c>true</c> if cards are face-up by default there, <c>false</c> if they are face-down, or <c>null</c> if the location has no default
    /// (for example <see cref="Location.Unknown"/> or <see cref="Location.Removed"/>), in which case the card keeps its current state.
    /// </returns>
    public static bool? GetDefaultFaceUp(this Location location)
    {
        if ((location & (Location.Trash | Location.Field | Location.Playing)) != Location.Unknown)
        {
            return true;
        }

        if ((location & (Location.Deck | Location.DigiEggDeck | Location.Hand | Location.Security)) != Location.Unknown)
        {
            return false;
        }

        return null;
    }
}
