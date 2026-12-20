namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Types;
using AtomicActions.Memory;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Characters;
using GameplayServices.Attack;
using GameplayServices.Play;
using Mocking;
using Xunit;

/// <summary>
/// Developer requirement: a Digimon that was played cannot attack. Specifically, a character created by <see cref="PlayCardService.PlayCards"/>
/// cannot attack during the turn it was played in, and can attack from the next turn its controller has.
/// </summary>
public class PlayedCharacterAttackShould
{
    private static readonly Player Player0 = new(0);
    private static readonly Player Player1 = new(1);

    [Fact]
    public async Task NotBeAbleToAttackInTheTurnItWasPlayed()
    {
        var setup = Create();

        var character = await PlayDigimon(setup, Player0);

        Assert.False(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));
        Assert.DoesNotContain(
            setup.GetRequiredService<AttackService>().GetAttackOptions(Player0),
            option => option.Attacker == character.Id);
    }

    [Fact]
    public async Task BeAbleToAttackInItsControllersNextTurn()
    {
        var setup = Create();
        var character = await PlayDigimon(setup, Player0);

        // Player 1 has a turn, then it is Player 0's turn again.
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.NewTurn();
        gameStateRepository.NewTurn();

        Assert.True(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));
        Assert.Contains(
            setup.GetRequiredService<AttackService>().GetAttackOptions(Player0),
            option => option.Attacker == character.Id);
    }

    [Fact]
    public async Task BeAbleToAttackInItsControllersTurnWhenItWasPlayedInTheOpponentsTurn()
    {
        // It is Player 0's turn. Player 1 plays a Digimon (for example, from an effect), and it can attack in Player 1's very next turn.
        var setup = Create();

        // Memory is one shared counter, so give Player 1 the memory to pay for the play.
        setup.GetRequiredService<IMemoryService>().SetMemory(Player1, 10);
        var character = await PlayDigimon(setup, Player1);
        Assert.False(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));

        setup.GetRequiredService<IGameStateRepository>().NewTurn();

        Assert.True(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));
    }

    [Fact]
    public void BeAbleToAttackWhenPlacedOnTheFieldWithoutBeingPlayed()
    {
        // Only a character put onto the field by PlayCards is restricted. Test setup, and any other way of getting
        // a character onto the field, does not go through the play rules.
        var setup = Create();
        var (characterId, _) = setup.PuzzleHandler.AddCharacterOnField(Player0, NewCard(), Location.BattleArea);

        var character = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(characterId);

        Assert.Null(character.TurnPlayed);
        Assert.True(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));
    }

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IMemoryService>().SetMemory(Player0, 10);
        return setup;
    }

    /// <summary>Plays a Digimon from the player's hand to the battle area with <see cref="PlayCardService.PlayCards"/>.</summary>
    private static async Task<GameCharacter> PlayDigimon(PuzzleHandlerMockCreation setup, Player player)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, NewCard(), Location.Hand);
        var card = setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([card], player);

        Assert.Equal(1, played);
        return setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId)!;
    }

    private static Card NewCard() => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 3,
        Dp = 1000,
    };
}
