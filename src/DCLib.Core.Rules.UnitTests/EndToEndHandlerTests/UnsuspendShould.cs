namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using Data;
using Data.Types;
using Mocking;
using Rules.Repositories.GameCharacterRepository;

public class UnsuspendShould
{
    [Fact]
    public async Task UnsuspendASuspendedCharacter()
    {
        var (setup, characterId) = NewScenario();
        var characters = setup.GetRequiredService<IGameCharacterRepository>();
        characters.SetSuspended(characterId, Position.Suspended);

        var unsuspended = await setup.GetRequiredService<IGameStateService>().Unsuspend([characterId]);

        Assert.Equal(1, unsuspended);
        Assert.Equal(Position.Unsuspended, characters.Get(characterId)!.Suspended);
    }

    [Fact]
    public async Task NotCountACharacterThatIsAlreadyUnsuspended()
    {
        var (setup, characterId) = NewScenario();

        var unsuspended = await setup.GetRequiredService<IGameStateService>().Unsuspend([characterId]);

        Assert.Equal(0, unsuspended);
    }

    private static (PuzzleHandlerMockCreation Setup, GameCharacterId CharacterId) NewScenario()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var (characterId, _) = setup.PuzzleHandler.AddCharacterOnField(new Player(0), new Card
        {
            SetId = "SET-1", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 1, Dp = 1000,
        }, Location.BattleArea);
        return (setup, characterId);
    }
}
