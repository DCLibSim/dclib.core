namespace DCLib.Core.Services.GameMessageService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.GameMessageService.Models;


/// <summary>
/// A service used for sending back messages to the server from the Core Game Calculator.
/// </summary>
public sealed class GameMessageService : IGameMessageService

{
    List<GameMessage> messageHistory;

    public GameMessageService()
    {
        messageHistory = [];
    }

    public void InitializeGame(Dictionary<Guid, GameCard> cards)
    {
    }

    public bool ChooseYesNo(Player player)
    {
        return true;
    }

    public Guid ChooseCard(Player player, List<Guid> chooseableCrads)
    {
        return chooseableCrads.First();
    }

    public void UpdateCardPosition(Guid fieldIdentifier, Location location, bool suspended, bool faceUp)
    {

    }
}