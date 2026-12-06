namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// End-to-end scenarios for custom applied effects: an integer at or above the custom start that a Lua script passes in as an
/// effect, applies to a target, and that a separate script then asks about.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-12):
/// <list type="bullet">
/// <item><description>Any int at or above <c>CustomStart</c> is a custom applied effect. The engine stores and returns it unchanged and does not
/// give it built-in meaning.</description></item>
/// <item><description>One script can apply a custom effect, and another, separate script can find it on a target with the same integer and read its
/// value.</description></item>
/// <item><description>A custom effect never changes a built-in value such as DP, and a built-in effect query never returns it.</description></item>
/// <item><description>Custom effects can sit on a player (a global effect), and are found for that player only.</description></item>
/// </list>
/// These tests are written before the engine change and are expected to fail until it is made.
/// ASSUMED (not verified against the source, check before running): that continuous abilities are visible to
/// <c>GetAppliedEffectsFor*</c> as soon as they are registered, and that a player-handled continuous effect is registered with
/// <see cref="AbilityTypeModifier.Player"/>. Adjust to match how existing player effects are registered. Replace the local constants with
/// the engine's once it exists.
/// </remarks>
public sealed class CustomAppliedEffectsShould
{
    // TODO: replace with the engine's constant once it exists.
    private const int CustomStart = 1 << 24;

    private static readonly AppliedEffect CustomA = (AppliedEffect)(CustomStart + 1);
    private static readonly AppliedEffect CustomB = (AppliedEffect)(CustomStart + 2);

    [Fact]
    public void ApplyACustomEffectToTheCharacterItsAbilityIsRegisteredOn()
    {
        // Requirement: a script applies its own effect to a character, and the engine reports it under that custom integer.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup, new Player(0));
        var abilityId = RegisterContinuous(setup, cardId, characterId, CustomA, value: 1);

        var found = setup.GetRequiredService<IAppliedEffectService>().GetAppliedEffectsForCharacter(characterId, CustomA);

        Assert.Contains(abilityId, found.Select(a => a.AbilityIdentifier));
    }

    [Fact]
    public void LetAnotherScriptReadTheEffectAndItsValue()
    {
        // Requirement: "check that it is affected by this card's effect". A second script looks the effect up by the same integer
        // and reads its value.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup, new Player(0));
        RegisterContinuous(setup, cardId, characterId, CustomA, value: 7);
        var appliedEffects = setup.GetRequiredService<IAppliedEffectService>();

        var effect = appliedEffects.GetLastAppliedEffectsForCharacter(characterId, CustomA);

        Assert.NotNull(effect);
        Assert.Equal(7, appliedEffects.GetAbilityValue(effect, null, characterId, null, null, Reason.Effect));
    }

    [Fact]
    public void KeepDifferentCustomEffectsIndependent()
    {
        // Requirement: custom effects with different integers never cross, and a built-in effect query never returns a custom one.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup, new Player(0));
        RegisterContinuous(setup, cardId, characterId, CustomA, value: 1);
        var appliedEffects = setup.GetRequiredService<IAppliedEffectService>();

        Assert.Empty(appliedEffects.GetAppliedEffectsForCharacter(characterId, CustomB));
        Assert.Empty(appliedEffects.GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDelete));
    }

    [Fact]
    public void NotChangeABuiltInValueBecauseOfACustomEffect()
    {
        // Requirement: a custom effect has no built-in meaning. A character with one keeps its printed DP.
        var setup = NewDuel();
        var (cardId, characterId) = AddDigimon(setup, new Player(0));
        RegisterContinuous(setup, cardId, characterId, CustomA, value: 5000);
        var characterService = setup.GetRequiredService<IQueryCharacterService>();

        Assert.Equal(1000, characterService.GetDp(characterService.GetCharacter(characterId)!));
    }

    [Fact]
    public void ApplyACustomEffectToAPlayerAndNoOneElse()
    {
        // Requirement: a global effect assigned to a player, for example a floodgate. It is found for that player only.
        var setup = NewDuel();
        var (cardId, _) = AddDigimon(setup, new Player(0));
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Player);
        abilityService.SetEffect(abilityId, CustomA);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId, new Player(0));
        var appliedEffects = setup.GetRequiredService<IAppliedEffectService>();

        Assert.Contains(abilityId, appliedEffects.GetAppliedEffectsForPlayer(new Player(0), CustomA).Select(a => a.AbilityIdentifier));
        Assert.Empty(appliedEffects.GetAppliedEffectsForPlayer(new Player(1), CustomA));
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(new Player(0), 10);
        return setup;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) AddDigimon(PuzzleHandlerMockCreation setup, Player player)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = "CA-DIGIMON", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 0, Dp = 1000,
        }, Location.BattleArea | Location.TopCard);
        return (cardId, setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
    }

    /// <summary>A continuous ability with a custom effect, registered directly on the character. No target function, so no Field modifier.</summary>
    private static AbilityId RegisterContinuous(
        PuzzleHandlerMockCreation setup, GameCardId cardId, GameCharacterId characterId, AppliedEffect effect, int value)
    {
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, effect);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => value);
        abilityService.RegisterAbility(abilityId, characterId);
        return abilityId;
    }
}