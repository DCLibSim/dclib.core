namespace DCLib.Core.Services.GameMessageService;

using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;
using Game.Types;
using Models;

/// <summary>
/// A service used for sending back messages to the server from the Core Game Calculator.
/// </summary>
internal sealed class GameMessageService : IGameMessageService
{
    private readonly List<GameMessage> messageHistory = [];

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