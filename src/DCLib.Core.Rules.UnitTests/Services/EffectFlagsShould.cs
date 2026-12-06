namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// The public flag API on <see cref="IAbilityService"/> (<c>RegisterFlag</c> and <c>GetFlag</c>): the state an Event Hook records for other abilities to read.
/// </summary>
/// <remarks>
/// Requirements (agreed 2026-11-22): a flag is registered on a handler, which is a card, a character or a player, in a group. It reads as a count of
/// registrations. Different handlers (including a card and its own character) and different groups are separate flags. A flag registered with a reset
/// event is cleared by that event, and one registered without is never cleared.
/// </remarks>
public sealed class EffectFlagsShould
{
    private const uint Deleted = 1;
    private const uint Other = 2;

    [Fact]
    public void ReadAsZeroUntilRegistered()
    {
        var abilityService = NewDuel().GetRequiredService<IAbilityService>();

        Assert.Equal(0, abilityService.GetFlag(new Player(0), Deleted));
    }

    [Fact]
    public void CountEachRegistration()
    {
        var abilityService = NewDuel().GetRequiredService<IAbilityService>();

        abilityService.RegisterFlag(new Player(0), Deleted);
        abilityService.RegisterFlag(new Player(0), Deleted);

        Assert.Equal(2, abilityService.GetFlag(new Player(0), Deleted));
    }

    [Fact]
    public void RegisterAFlagOnACard_ACharacter_AndAPlayerSeparately()
    {
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var (cardId, characterId) = AddDigimon(setup, new Player(0));

        abilityService.RegisterFlag(cardId, Deleted);

        Assert.Equal(1, abilityService.GetFlag(cardId, Deleted));
        Assert.Equal(0, abilityService.GetFlag(characterId, Deleted));
        Assert.Equal(0, abilityService.GetFlag(new Player(0), Deleted));

        abilityService.RegisterFlag(characterId, Deleted);
        abilityService.RegisterFlag(new Player(0), Deleted);

        Assert.Equal(1, abilityService.GetFlag(cardId, Deleted));
        Assert.Equal(1, abilityService.GetFlag(characterId, Deleted));
        Assert.Equal(1, abilityService.GetFlag(new Player(0), Deleted));
    }

    [Fact]
    public void KeepFlagsOnOtherPlayersAndGroupsSeparate()
    {
        var abilityService = NewDuel().GetRequiredService<IAbilityService>();

        abilityService.RegisterFlag(new Player(0), Deleted);

        Assert.Equal(0, abilityService.GetFlag(new Player(1), Deleted));
        Assert.Equal(0, abilityService.GetFlag(new Player(0), Other));
    }

    [Fact]
    public void ClearAFlagOnItsResetEvent_AndKeepOneWithoutAReset()
    {
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.RegisterFlag(new Player(0), Deleted, ResetEvent.TurnEnd);
        abilityService.RegisterFlag(new Player(0), Other);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(ResetEvent.TurnEnd);

        Assert.Equal(0, abilityService.GetFlag(new Player(0), Deleted));
        Assert.Equal(1, abilityService.GetFlag(new Player(0), Other));
    }

    [Fact]
    public void NotClearAFlagOnADifferentResetEvent()
    {
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.RegisterFlag(new Player(0), Deleted, ResetEvent.TurnEnd);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(ResetEvent.BattleEnd);

        Assert.Equal(1, abilityService.GetFlag(new Player(0), Deleted));
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(PuzzleHandlerMockCreation setup, Player player)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = "EF-DIGIMON", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 0, Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }
}
