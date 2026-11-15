namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// Custom timing (reset event) flags: a script registers an ability that resets on a timing the engine has no name for, and the
/// timing is later fired from outside. The engine treats the custom bits as opaque, the same way it does for custom trigger events.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-15, "tests for the timing and keyword flags, and fire the timing from C#"):
/// <list type="bullet">
/// <item><description>An ability whose reset information has a custom timing bit resets when that timing fires, and not when a
/// different timing fires.</description></item>
/// <item><description>A built-in timing still resets exactly as before, and an ability can have built-in and custom timings together.</description></item>
/// <item><description>The countdown applies to a custom timing as it does to a built-in one: 0 resets on the first firing, 1 on the second.</description></item>
/// <item><description>Firing a custom timing that no ability uses is not an error.</description></item>
/// </list>
/// These are written before the engine change and are expected to fail until it is made. Why they are expected to fail: <c>ResetEvent</c>
/// is split by <c>Enum.GetValues&lt;ResetEvent&gt;()</c> in <c>Ability.GetResetEventsForAbility</c>, <c>AbilityRepository.ResetAbilities</c>,
/// <c>ResetAbilitiesForHandlers</c> and <c>EffectFlagRepository</c>, so a bit that is not a declared member is never visited. This is
/// the same problem custom trigger events had, and it is not a precision problem: the values are small ints.
/// ASSUMED (not verified, check before running): that <c>IResetService</c> is resolvable from the test provider, and that a reset ability
/// is removed from its event list, which is how these tests observe a reset.
/// </remarks>
public sealed class CustomResetEventsShould
{
    // TODO: replace with the engine's constants once they exist. ResetEvent is a signed int, so a custom bit must stay below bit 31
    // (a bit-31 value is negative, and AbilityRepository.RegisterAbility skips abilities whose reset event is <= 0).
    private const ResetEvent CustomResetA = (ResetEvent)(1 << 20);
    private const ResetEvent CustomResetB = (ResetEvent)(1 << 21);

    [Fact]
    public void ResetAnAbilityWhenItsCustomTimingFires()
    {
        // Requirement: a custom timing resets the abilities registered on it.
        var setup = NewDuel();
        var abilityId = RegisterWithReset(setup, CustomResetA);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(CustomResetA);

        Assert.False(IsRegistered(setup, abilityId));
    }

    [Fact]
    public void NotResetAnAbilityWhenADifferentCustomTimingFires()
    {
        // Requirement: two different custom timings never cross.
        var setup = NewDuel();
        var abilityId = RegisterWithReset(setup, CustomResetA);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(CustomResetB);

        Assert.True(IsRegistered(setup, abilityId));
    }

    [Fact]
    public void NotResetACustomOnlyAbilityWhenABuiltInTimingFires()
    {
        // Requirement: an ability that resets only on a custom timing is not reset by turn end.
        var setup = NewDuel();
        var abilityId = RegisterWithReset(setup, CustomResetA);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(ResetEvent.TurnEnd);

        Assert.True(IsRegistered(setup, abilityId));
    }

    [Fact]
    public void KeepResettingABuiltInTimingAsBefore()
    {
        // Requirement (control): custom timings must not change how built-in timings work.
        var setup = NewDuel();
        var abilityId = RegisterWithReset(setup, ResetEvent.TurnEnd);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(ResetEvent.TurnEnd);

        Assert.False(IsRegistered(setup, abilityId));
    }

    [Theory]
    [InlineData(false)] // the built-in timing fires
    [InlineData(true)] // the custom timing fires
    public void ResetAnAbilityThatHasBothABuiltInAndACustomTiming(bool fireTheCustomTiming)
    {
        // Requirement: reset information can combine a built-in and a custom timing. Either one resets the ability.
        var setup = NewDuel();
        var abilityId = RegisterWithReset(setup, ResetEvent.TurnEnd | CustomResetA);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(fireTheCustomTiming ? CustomResetA : ResetEvent.TurnEnd);

        Assert.False(IsRegistered(setup, abilityId));
    }

    [Fact]
    public void WaitForTheCountdownOfACustomTiming()
    {
        // Requirement: the countdown works as it does for built-in timings (see ResetAbilitiesShould). A countdown of 0 resets on the first
        // firing, and a countdown of 1 counts the first firing and resets on the second.
        var setup = NewDuel();
        var abilityId = RegisterWithReset(setup, CustomResetA, countdown: 1);
        var resetService = setup.GetRequiredService<IResetService>();

        resetService.ResetAllForEvent(CustomResetA);
        Assert.True(IsRegistered(setup, abilityId));

        resetService.ResetAllForEvent(CustomResetA);
        Assert.False(IsRegistered(setup, abilityId));
    }

    [Fact]
    public void ResetOnlyTheAbilitiesOfTheCharacterThatTheCustomTimingIsAimedAt()
    {
        // Requirement: the per-character reset works for custom timings too. Two characters each have an ability on the same custom
        // timing, the timing fires for the first, and only the first one's ability is reset.
        // The reset matches the ability's own handler, so these abilities are registered to the characters themselves.
        var setup = NewDuel();
        var player = new Player(0);
        var (_, firstCharacter) = AddDigimon(setup, player, "RT-FIRST");
        var (_, secondCharacter) = AddDigimon(setup, player, "RT-SECOND");
        var first = RegisterWithReset(setup, CustomResetA, handler: firstCharacter);
        var second = RegisterWithReset(setup, CustomResetA, handler: secondCharacter);

        setup.GetRequiredService<IResetService>().ResetEventForCharacters([firstCharacter], CustomResetA);

        Assert.False(IsRegistered(setup, first));
        Assert.True(IsRegistered(setup, second));
    }

    [Fact]
    public void NotThrowWhenACustomTimingFiresAndNoAbilityUsesIt()
    {
        // Requirement: firing an unused custom timing is not an error, whichever repository it reaches.
        var setup = NewDuel();

        var exception = Record.Exception(() => setup.GetRequiredService<IResetService>().ResetAllForEvent(CustomResetB));

        Assert.Null(exception);
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(
        PuzzleHandlerMockCreation setup, Player player, string setId = "RT-DIGIMON")
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = setId, CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    /// <summary>
    /// Registers a triggered ability on a built-in event (so it can be looked up) with the given reset information.
    /// It is a character ability, so the per-character reset reaches it.
    /// </summary>
    private static AbilityId RegisterWithReset(
        PuzzleHandlerMockCreation setup, ResetEvent reset, int countdown = 0, AbilityHandler? handler = null)
    {
        AbilityHandler cardId = handler ?? AddDigimon(setup, new Player(0)).CardId;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetResetInformation(abilityId, reset, countdown);
        abilityService.RegisterAbility(abilityId, cardId);
        return abilityId;
    }

    // A reset removes the ability from its event list, so being listed under its event is what "still registered" means here.
    private static bool IsRegistered(PuzzleHandlerMockCreation setup, AbilityId abilityId) =>
        setup.GetRequiredService<IAbilityRepository>()
            .GetTriggeredAbilitiesByEvent(TriggerEvent.Played)
            .Any(ability => ability.AbilityIdentifier == abilityId);
}
