namespace DCLib.Core.Services.GameMessageService;

using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;
using Game.Types;

/// <summary>
/// A service used for sending back messages to the server from the Core Game Calculator.
/// </summary>
public interface IGameMessageService
{
    /// <summary>
    /// Requests the client chooses a card from among the listed
    /// Field Ids.
    /// </summary>
    /// <param name="player">The player who should make the choice.</param>
    /// <param name="chooseableCards">The list of field identifiers.</param>
    /// <returns>The field identifier chosen by the client.</returns>
    public Guid ChooseCard(Player player, List<Guid> chooseableCards);

    /// <summary>
    /// Sends back a Yes/No question to the client.
    /// </summary>
    /// <param name="player"></param>
    /// <returns></returns>
    public bool ChooseYesNo(Player player);

    internal void InitializeGame(Dictionary<Guid, GameCard> cards);

    /// <summary>
    /// Updates the card position for a card.
    /// </summary>
    /// <param name="fieldIdentifier">The card's field identifier.</param>
    /// <param name="location">The location to move the card to.</param>
    /// <param name="suspended">If the card is suspended.</param>
    /// <param name="faceUp">If the card is face-up.</param>
    public void UpdateCardPosition(Guid fieldIdentifier, Location location, bool suspended, bool faceUp);
}