namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// Timing queries: whether an ability has a given <see cref="Timing"/>, and which of a character's abilities do. <see cref="Timing"/> is a
/// purely categorical marker (the engine uses it for no rules), so a custom timing is a value the engine does not name, matched like any other.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-17, "timing based tests and game engine implementation"):
/// <list type="bullet">
/// <item><description>An ability has at most one <see cref="Timing"/>, so <c>HasTiming</c> is an exact match. It never matches
/// <see cref="Timing.None"/>.</description></item>
/// <item><description>A custom timing is stored as given and matched exactly. It never matches a built-in timing, and the reverse.</description></item>
/// <item><description>The query is asked of a handler, a character or a card (agreed 2026-11-18, widened from character only): <c>GetAbilitiesForHandlerWithTiming</c> returns the abilities that handler has,
/// and not another character's.</description></item>
/// <item><description>Setting a timing changes nothing else: no reset, no trigger, no repository index. It is category data only.</description></item>
/// </list>
/// ASSUMED (not verified, check before running): that an ability registered to a card with the Character modifier is handled by the card's
/// character, which is how <c>QueryAbilityService.GetAbilitiesRegisteredToHandler</c> resolves it (the same assumption as the keyword tests).
/// </remarks>
public sealed class TimingQueriesShould
{
    // The engine never names this, so it is custom. Timing is an id (built-ins are 1 to 19).
    private const Timing CustomTiming = (Timing)(1 << 16);

    [Theory]
    [InlineData(Timing.OnPlay, Timing.OnPlay, true)]
    [InlineData(Timing.OnPlay, Timing.WhenDigivolve, false)]
    [InlineData(Timing.OnPlay, Timing.None, false)]
    [InlineData(Timing.None, Timing.None, false)]
    public void MatchAnAbilityTimingExactly(Timing has, Timing asked, bool expected)
    {
        // Requirement: an ability has one timing. Asking for a different one, or for None, never matches.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, timing: has);

        Assert.Equal(expected, setup.GetRequiredService<IAbilityService>().HasTiming(abilityId, asked));
    }

    [Fact]
    public void MatchACustomTimingAndNotABuiltInOne()
    {
        // Requirement: a custom timing is stored as given and matched exactly. It does not match a built-in timing, and the reverse.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, timing: CustomTiming);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.True(abilityService.HasTiming(abilityId, CustomTiming));
        Assert.False(abilityService.HasTiming(abilityId, Timing.OnPlay));
        Assert.False(abilityService.HasTiming(abilityId, CustomTiming + 1));
        Assert.Equal(CustomTiming, abilityService.GetTiming(abilityId));
    }

    [Fact]
    public void KeepTheTimingWhenItIsChangedAfterCreation()
    {
        // Requirement: SetTiming replaces the previous timing, built-in or custom, before the ability is registered.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(AddDigimon(setup).CardId);

        abilityService.SetTiming(abilityId, Timing.OnPlay);
        abilityService.SetTiming(abilityId, CustomTiming);

        Assert.Equal(CustomTiming, abilityService.GetTiming(abilityId));
        Assert.False(abilityService.HasTiming(abilityId, Timing.OnPlay));
    }

    [Fact]
    public void ReturnOnlyTheAbilitiesOfTheCharacterThatHaveTheTiming()
    {
        // Requirement: the query is asked of one character. Two characters have an On Play ability and the first also has a custom one.
        // Asking the first for On Play returns only its On Play ability.
        var setup = NewDuel();
        var (firstCard, firstCharacter) = AddDigimon(setup, "TM-FIRST");
        var (secondCard, _) = AddDigimon(setup, "TM-SECOND");
        var firstOnPlay = RegisterOnCharacter(setup, firstCard, timing: Timing.OnPlay);
        RegisterOnCharacter(setup, firstCard, timing: CustomTiming);
        RegisterOnCharacter(setup, secondCard, timing: Timing.OnPlay);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.Equal(new[] { firstOnPlay }, abilityService.GetAbilitiesForHandlerWithTiming(firstCharacter, Timing.OnPlay));
        Assert.Single(abilityService.GetAbilitiesForHandlerWithTiming(firstCharacter, CustomTiming));
        Assert.Empty(abilityService.GetAbilitiesForHandlerWithTiming(firstCharacter, Timing.Counter));
    }

    [Fact]
    public void NotReturnAnAbilityThatTheCharacterDoesNotHandle()
    {
        // Requirement: only abilities the character handles count. An ability on the card without the Character modifier is handled
        // by the card, not the character, so it is not one of the character's abilities.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup);
        RegisterOnCharacter(setup, cardId, timing: Timing.OnPlay, modifier: AbilityTypeModifier.None);

        var found = setup.GetRequiredService<IAbilityService>().GetAbilitiesForHandlerWithTiming(characterId, Timing.OnPlay);

        Assert.Empty(found);
    }

    [Fact]
    public void ReturnTheAbilitiesOfACardWhenAskedOfTheCard()
    {
        // Requirement (agreed 2026-11-18): the query takes any handler, not just a character. Asked of a card, it returns the abilities
        // registered to that card, including one that is handled by the card itself (no Character modifier), and not another card's.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, "TM-FIRST");
        var (otherCardId, _) = AddDigimon(setup, "TM-SECOND");
        var cardOnPlay = RegisterOnCharacter(setup, cardId, timing: Timing.OnPlay, modifier: AbilityTypeModifier.None);
        RegisterOnCharacter(setup, otherCardId, timing: Timing.OnPlay, modifier: AbilityTypeModifier.None);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.Equal(new[] { cardOnPlay }, abilityService.GetAbilitiesForHandlerWithTiming(cardId, Timing.OnPlay));
        Assert.Empty(abilityService.GetAbilitiesForHandlerWithTiming(cardId, Timing.Counter));
    }

    [Fact]
    public void NeverMatchNoneWhenAskingACharacter()
    {
        // Requirement: None is "no timing", so asking a character for None returns nothing, even for abilities that have no timing.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup);
        RegisterOnCharacter(setup, cardId);

        Assert.Empty(setup.GetRequiredService<IAbilityService>().GetAbilitiesForHandlerWithTiming(characterId, Timing.None));
    }

    [Fact]
    public void NotChangeWhereTheAbilityIsListedWhenItHasACustomTiming()
    {
        // Requirement: a timing is category data only. An ability with a custom timing is still found under its trigger event,
        // exactly as one with no timing is.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, timing: CustomTiming);

        var listed = setup.GetRequiredService<IAbilityRepository>()
            .GetTriggeredAbilitiesByEvent(TriggerEvent.Played);

        Assert.Contains(listed, ability => ability.AbilityIdentifier == abilityId);
    }

    [Fact]
    public void MatchThroughTheQueryServiceForARegisteredAbility()
    {
        // Requirement: the internal query service is the one place the matching rule lives. It agrees with the public API.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup);
        var abilityId = RegisterOnCharacter(setup, cardId, timing: Timing.WhenAttacking);
        var query = setup.GetRequiredService<IQueryAbilityService>();

        var registered = query.GetAbilitiesForHandlerWithTiming(characterId, Timing.WhenAttacking).Single();

        Assert.Equal(abilityId, registered.AbilityIdentifier);
        Assert.True(query.HasTiming(registered, Timing.WhenAttacking));
        Assert.False(query.HasTiming(registered, Timing.OnPlay));
        Assert.False(query.HasTiming(registered, Timing.None));
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(PuzzleHandlerMockCreation setup, string setId = "TM-DIGIMON")
    {
        var player = new Player(0);
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = setId, CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 0, Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    private static AbilityId RegisterOnCharacter(
        PuzzleHandlerMockCreation setup,
        GameCardId cardId,
        Timing timing = Timing.None,
        AbilityTypeModifier modifier = AbilityTypeModifier.Character)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, modifier);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetTiming(abilityId, timing);
        abilityService.RegisterAbility(abilityId, cardId);
        return abilityId;
    }
}
