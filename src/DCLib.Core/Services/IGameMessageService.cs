namespace DCLib.Core.Services;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;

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

    public void UpdateCardPosition(Guid fieldIdentifier, Location location, global::System.Boolean suspended, global::System.Boolean faceUp);
}