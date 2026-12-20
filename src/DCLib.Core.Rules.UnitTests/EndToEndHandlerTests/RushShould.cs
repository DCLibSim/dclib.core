namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using AtomicActions.Memory;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DerivedQueryServices.Characters;
using GameplayServices.Attack;
using GameplayServices.Play;
using Mocking;
using Xunit;

/// <summary>
/// Developer requirement: &lt;Rush&gt; lets a character attack in the turn it was played. It is a continuous ability with the Rush keyword
/// and the <see cref="AppliedEffect.Rush"/> effect. Without it, a played character cannot attack in that turn
/// (see <see cref="PlayedCharacterAttackShould"/>).
/// </summary>
public class RushShould
{
    private static readonly Player Player0 = new(0);

    [Fact]
    public async Task LetACharacterAttackInTheTurnItWasPlayed()
    {
        var setup = Create();
        var character = await PlayDigimon(setup);
        Assert.False(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));

        AddRush(setup, character);

        Assert.True(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(character));
        Assert.Contains(
            setup.GetRequiredService<AttackService>().GetAttackOptions(Player0),
            option => option.Attacker == character.Id);
    }

    [Fact]
    public async Task NotLetAnotherPlayedCharacterAttackInTheTurnItWasPlayed()
    {
        var setup = Create();
        var played = await PlayDigimon(setup);
        var (otherId, _) = setup.PuzzleHandler.AddCharacterOnField(Player0, NewCard(), Location.BattleArea);
        var other = setup.GetRequiredService<IQueryCharacterService>().GetCharacter(otherId);

        AddRush(setup, other);

        Assert.False(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(played));
        Assert.True(setup.GetRequiredService<IQueryCharacterService>().IsAbleToAttack(other));
    }

    private static void AddRush(PuzzleHandlerMockCreation setup, GameCharacter character)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(character.TopCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetKeyword(abilityId, AbilityKeyword.Rush);
        abilityService.SetEffect(abilityId, AppliedEffect.Rush);
        abilityService.SetLocation(abilityId, Location.BattleArea);

        // Applied effects that check whether something applies only count with a value of 1 or more.
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId, character.Id);
    }

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IMemoryService>().SetMemory(Player0, 10);
        return setup;
    }

    /// <summary>Plays a Digimon from the hand to the battle area with <see cref="PlayCardService.PlayCards"/>.</summary>
    private static async Task<GameCharacter> PlayDigimon(PuzzleHandlerMockCreation setup)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var card = setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;

        var played = await setup.GetRequiredService<PlayCardService>().PlayCards([card], Player0);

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
