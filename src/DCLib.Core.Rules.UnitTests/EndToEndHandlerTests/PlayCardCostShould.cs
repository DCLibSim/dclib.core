namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AtomicActions.Memory;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using GameHandlers;
using Mocking;
using NSubstitute;

/// <summary>
/// Play card through <see cref="PuzzleHandler"/>: memory payment for a played card.
/// Scenarios not yet covered (waiting on confirmed expectations): interrupt cancel clean-up of limbo
/// characters, <c>ReducePaidCost</c>, <c>PlayInterrupt</c> ordering, unplayable cards.
/// </summary>
public class PlayCardCostShould
{
    [Theory]
    [InlineData(3, 7)]
    [InlineData(0, 10)]
    public async Task PayThePlayCostFromMemory(int playCost, int expectedMemory)
    {
        // Requirement: playing a card creates its character and pays its play cost (0 pays nothing).
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        puzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IMemoryService>().SetMemory(new Player(0), 10);
        var cardId = puzzleHandler.AddCardToLocation(
            new Player(0),
            new Card
            {
                SetId = "TEST-001",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 1,
                PlayCost = (short) playCost,
                Dp = 1000,
            },
            Location.Hand);

        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PlayCardAction(cardId));
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        await puzzleHandler.HandleAsync();

        Assert.NotNull(characterRepository.GetCharacterFromCard(cardId));
        Assert.Equal(expectedMemory, gameStateRepository.GetMemory(new Player(0)));
    }
}
