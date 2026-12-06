namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// Keyword queries: whether an ability <em>is</em> a keyword, whether it <em>performs</em> keyword actions, and which of a character's
/// abilities do. Custom keywords are values the engine does not name, and are matched like any other value.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-15):
/// <list type="bullet">
/// <item><description>An ability is at most one <see cref="AbilityKeyword"/>, so <c>IsKeyword</c> is an exact match. It never matches
/// <see cref="AbilityKeyword.None"/>.</description></item>
/// <item><description>An ability can perform several <see cref="EffectKeyword"/> actions, so <c>HasKeywordAction</c> is true only when every
/// requested flag is set. It never matches <see cref="EffectKeyword.None"/>.</description></item>
/// <item><description>Custom values are matched the same way, and are stored as given.</description></item>
/// <item><description>The queries are asked of a handler, a character or a card (agreed 2026-11-18, widened from character only): <c>GetAbilitiesForHandlerWithKeyword</c> returns the abilities that handler
/// has, and not another handler's.</description></item>
/// </list>
/// ASSUMED (not verified, check before running): that an ability registered to a card with the Character modifier is handled by the card's
/// character, which is how <c>QueryAbilityService.GetAbilitiesRegisteredToHandler</c> resolves it.
/// </remarks>
public sealed class KeywordQueriesShould
{
    // The engine never names these, so they are custom. AbilityKeyword is an id (built-ins are 1 to 26), EffectKeyword is a set of bits.
    private const AbilityKeyword CustomKeyword = (AbilityKeyword)(1 << 16);
    private const EffectKeyword CustomAction = (EffectKeyword)(1 << 16);

    [Theory]
    [InlineData(AbilityKeyword.Blocker, AbilityKeyword.Blocker, true)]
    [InlineData(AbilityKeyword.Blocker, AbilityKeyword.Rush, false)]
    [InlineData(AbilityKeyword.Blocker, AbilityKeyword.None, false)]
    [InlineData(AbilityKeyword.None, AbilityKeyword.None, false)]
    public void MatchAnAbilityKeywordExactly(AbilityKeyword has, AbilityKeyword asked, bool expected)
    {
        // Requirement: an ability is one keyword. Asking for a different one, or for None, never matches.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, keyword: has);

        Assert.Equal(expected, setup.GetRequiredService<IAbilityService>().IsKeyword(abilityId, asked));
    }

    [Fact]
    public void MatchACustomAbilityKeywordAndNotABuiltInOne()
    {
        // Requirement: a custom keyword is stored as given and matched exactly. It does not match a built-in keyword whose
        // value it happens to contain, and the reverse.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, keyword: CustomKeyword);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.True(abilityService.IsKeyword(abilityId, CustomKeyword));
        Assert.False(abilityService.IsKeyword(abilityId, AbilityKeyword.Blocker));
        Assert.Equal(CustomKeyword, abilityService.GetKeyword(abilityId));
    }

    [Theory]
    [InlineData(EffectKeyword.Recover, EffectKeyword.Recover, true)]
    [InlineData(EffectKeyword.Recover | EffectKeyword.Draw, EffectKeyword.Draw, true)]
    [InlineData(EffectKeyword.Recover | EffectKeyword.Draw, EffectKeyword.Recover | EffectKeyword.Draw, true)]
    [InlineData(EffectKeyword.Recover, EffectKeyword.Recover | EffectKeyword.Draw, false)]
    [InlineData(EffectKeyword.Recover, EffectKeyword.Delay, false)]
    [InlineData(EffectKeyword.Recover, EffectKeyword.None, false)]
    public void MatchKeywordActionsOnlyWhenEveryFlagIsSet(EffectKeyword has, EffectKeyword asked, bool expected)
    {
        // Requirement: an ability can perform several keyword actions. Every requested flag must be set, and asking for None never matches.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, keywordAction: has);

        Assert.Equal(expected, setup.GetRequiredService<IAbilityService>().HasKeywordAction(abilityId, asked));
    }

    [Fact]
    public void MatchACustomKeywordActionAlongsideABuiltInOne()
    {
        // Requirement: a custom keyword action is a bit the engine does not name. It combines with built-in actions and is matched like them.
        var setup = NewDuel();
        var abilityId = RegisterOnCharacter(setup, AddDigimon(setup).CardId, keywordAction: EffectKeyword.Recover | CustomAction);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.True(abilityService.HasKeywordAction(abilityId, CustomAction));
        Assert.True(abilityService.HasKeywordAction(abilityId, EffectKeyword.Recover | CustomAction));
        Assert.False(abilityService.HasKeywordAction(abilityId, EffectKeyword.Draw | CustomAction));
        Assert.Equal(EffectKeyword.Recover | CustomAction, abilityService.GetKeywordAction(abilityId));
    }

    [Fact]
    public void ReturnOnlyTheAbilitiesOfTheCharacterThatHaveTheKeyword()
    {
        // Requirement: the query is asked of one character. Two characters have a Blocker ability and the first also has a Rush ability.
        // Asking the first for Blocker returns only its Blocker ability.
        var setup = NewDuel();
        var (firstCard, firstCharacter) = AddDigimon(setup, "KW-FIRST");
        var (secondCard, _) = AddDigimon(setup, "KW-SECOND");
        var firstBlocker = RegisterOnCharacter(setup, firstCard, keyword: AbilityKeyword.Blocker);
        RegisterOnCharacter(setup, firstCard, keyword: AbilityKeyword.Rush);
        RegisterOnCharacter(setup, secondCard, keyword: AbilityKeyword.Blocker);

        var found = setup.GetRequiredService<IAbilityService>().GetAbilitiesForHandlerWithKeyword(firstCharacter, AbilityKeyword.Blocker);

        Assert.Equal(new[] { firstBlocker }, found);
    }

    [Fact]
    public void ReturnTheAbilitiesOfTheCharacterThatPerformAKeywordAction()
    {
        // Requirement: the same for keyword actions, including a custom action bit.
        var setup = NewDuel();
        var (firstCard, firstCharacter) = AddDigimon(setup, "KW-FIRST");
        var (secondCard, _) = AddDigimon(setup, "KW-SECOND");
        var recovers = RegisterOnCharacter(setup, firstCard, keywordAction: EffectKeyword.Recover | CustomAction);
        RegisterOnCharacter(setup, firstCard, keywordAction: EffectKeyword.Draw);
        RegisterOnCharacter(setup, secondCard, keywordAction: EffectKeyword.Recover | CustomAction);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.Equal(new[] { recovers }, abilityService.GetAbilitiesForHandlerWithKeywordAction(firstCharacter, EffectKeyword.Recover));
        Assert.Equal(new[] { recovers }, abilityService.GetAbilitiesForHandlerWithKeywordAction(firstCharacter, CustomAction));
        Assert.Empty(abilityService.GetAbilitiesForHandlerWithKeywordAction(firstCharacter, EffectKeyword.Delay));
    }

    [Fact]
    public void NotReturnAnAbilityThatTheCharacterDoesNotHandle()
    {
        // Requirement: only abilities the character handles count. An ability on the card without the Character modifier is handled
        // by the card, not the character, so it is not one of the character's abilities.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup);
        RegisterOnCharacter(setup, cardId, keyword: AbilityKeyword.Blocker, modifier: AbilityTypeModifier.None);

        var found = setup.GetRequiredService<IAbilityService>().GetAbilitiesForHandlerWithKeyword(characterId, AbilityKeyword.Blocker);

        Assert.Empty(found);
    }

    [Fact]
    public void ReturnTheAbilitiesOfACardWhenAskedOfTheCard()
    {
        // Requirement (agreed 2026-11-18): the query takes any handler, not just a character. Asked of a card, it returns the abilities
        // registered to that card, including one that is handled by the card itself (no Character modifier), and not another card's.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, "KW-FIRST");
        var (otherCardId, _) = AddDigimon(setup, "KW-SECOND");
        var cardBlocker = RegisterOnCharacter(setup, cardId, keyword: AbilityKeyword.Blocker, modifier: AbilityTypeModifier.None);
        RegisterOnCharacter(setup, otherCardId, keyword: AbilityKeyword.Blocker, modifier: AbilityTypeModifier.None);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.Equal(new[] { cardBlocker }, abilityService.GetAbilitiesForHandlerWithKeyword(cardId, AbilityKeyword.Blocker));
        Assert.Empty(abilityService.GetAbilitiesForHandlerWithKeyword(cardId, AbilityKeyword.Rush));
    }

    [Fact]
    public void NeverMatchNoneWhenAskingACharacter()
    {
        // Requirement: None is "no keyword", so asking a character for None returns nothing, even for abilities that have no keyword.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup);
        RegisterOnCharacter(setup, cardId);
        var abilityService = setup.GetRequiredService<IAbilityService>();

        Assert.Empty(abilityService.GetAbilitiesForHandlerWithKeyword(characterId, AbilityKeyword.None));
        Assert.Empty(abilityService.GetAbilitiesForHandlerWithKeywordAction(characterId, EffectKeyword.None));
    }

    [Fact]
    public void MatchThroughTheQueryServiceForARegisteredAbility()
    {
        // Requirement: the internal query service is the one place the matching rules live. It agrees with the public API.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup);
        var abilityId = RegisterOnCharacter(setup, cardId, keyword: AbilityKeyword.Piercing, keywordAction: EffectKeyword.Blitz);
        var query = setup.GetRequiredService<IQueryAbilityService>();

        var registered = query.GetAbilitiesForHandlerWithKeyword(characterId, AbilityKeyword.Piercing).Single();

        Assert.Equal(abilityId, registered.AbilityIdentifier);
        Assert.True(query.IsKeyword(registered, AbilityKeyword.Piercing));
        Assert.True(query.HasKeywordAction(registered, EffectKeyword.Blitz));
        Assert.False(query.IsKeyword(registered, AbilityKeyword.Blocker));
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(PuzzleHandlerMockCreation setup, string setId = "KW-DIGIMON")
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
        AbilityKeyword keyword = AbilityKeyword.None,
        EffectKeyword keywordAction = EffectKeyword.None,
        AbilityTypeModifier modifier = AbilityTypeModifier.Character)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, modifier);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetKeyword(abilityId, keyword);
        abilityService.SetKeywordAction(abilityId, keywordAction);
        abilityService.RegisterAbility(abilityId, cardId);
        return abilityId;
    }
}
