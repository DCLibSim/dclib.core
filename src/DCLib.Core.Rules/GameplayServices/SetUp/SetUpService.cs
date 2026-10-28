namespace DCLib.Core.Rules.GameplayServices.SetUp;

using DCLib.Core.Data;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;

internal sealed class SetUpService
{
    private IGameCardRepository gameCardRepository;
    private IGameFieldRepository gameFieldRepository;

    public SetUpService(IGameCardRepository gameCardRepository, IGameFieldRepository gameFieldRepository)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public void InitializeFields(IEnumerable<Card> player0Cards, IEnumerable<Card> player1Cards)
    {
        // Set up Player 0.
        var player0GameCards = player0Cards.Select(c => gameCardRepository.Add(c, 0));
        gameFieldRepository.AddPlayerField(0, player0GameCards);
        
        // Set up Player 1.
        var player1GameCards = player1Cards.Select(c => gameCardRepository.Add(c, 0));
        gameFieldRepository.AddPlayerField(0, player1GameCards);
    }

    public void StartGame()
    {
        // TODO: Draw each player's hands, mulligan, and also set up security here.
    }
}