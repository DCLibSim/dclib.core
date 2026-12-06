namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Delegates;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// Coverage for applied-effect immunity, including selective suppression, immunity
/// interactions, and abilities that are exempt from immunity.
/// </summary>
public class AppliedEffectImmunityShould
{
    [Fact]
    public void SuppressOnlyTheAppliedEffectThatImmunityRejects()
    {
        // Arrange
        var (setup, characterId, cardId) = CreateCharacter();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        var suppressedAbility = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.CannotDigivolve,
            (_, _, _, _, _, _) => 1);

        var permittedAbility = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.CannotDigivolve,
            (_, _, _, _, _, _) => 1);

        RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, targetAbility, _) =>
                targetAbility == suppressedAbility ? 1 : 0);

        // Act
        var applicableAbilities = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();

        // Assert - immunity rejects only the specified ability, not every effect of that type.
        Assert.DoesNotContain(suppressedAbility, applicableAbilities);
        Assert.Contains(permittedAbility, applicableAbilities);
    }

    [Fact]
    public void AllowAnAppliedEffectWhenImmunityReturnsZero()
    {
        // Arrange
        var (setup, characterId, cardId) = CreateCharacter();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        var targetAbility = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.CannotDigivolve,
            (_, _, _, _, _, _) => 1);

        RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, _, _) => 0);

        // Act
        var applicableAbilities = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();

        // Assert
        Assert.Contains(targetAbility, applicableAbilities);
    }

    [Fact]
    public void SuppressAnAppliedEffectWhenAnyImmunityRejectsIt()
    {
        // Arrange
        var (setup, characterId, cardId) = CreateCharacter();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        var targetAbility = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.CannotDigivolve,
            (_, _, _, _, _, _) => 1);

        RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, targetAbilityId, _) =>
                targetAbilityId == targetAbility ? 0 : 1);

        RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, targetAbilityId, _) =>
                targetAbilityId == targetAbility ? 1 : 0);

        // Act
        var applicableAbilities = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();

        // Assert - a single immunity rejecting the ability is sufficient.
        Assert.DoesNotContain(targetAbility, applicableAbilities);
    }

    [Fact]
    public void AllowImmunityEffectsToCoexistWithoutSuppressingEachOther()
    {
        // Arrange
        var (setup, characterId, cardId) = CreateCharacter();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        var firstImmunity = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, _, _) => 1);

        var secondImmunity = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, _, _) => 1);

        // Act
        var applicableImmunities = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.ImmuneToEffect)
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();

        // Assert - immunity effects bypass other immunity effects to avoid circular dependencies.
        Assert.Contains(firstImmunity, applicableImmunities);
        Assert.Contains(secondImmunity, applicableImmunities);
    }

    [Fact]
    public void AllowRuleAbilitiesDespiteImmunity()
    {
        // Arrange
        var (setup, characterId, cardId) = CreateCharacter();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        var ruleAbility = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.CannotDigivolve,
            (_, _, _, _, _, _) => 1,
            AbilityTypeModifier.Rule);

        RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            (_, _, _, _, _, _) => 1);

        // Act
        var applicableAbilities = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();

        // Assert
        Assert.Contains(ruleAbility, applicableAbilities);
    }

    [Fact]
    public void AllowAnAppliedEffectWhenImmunityCannotResolveAValue()
    {
        // Arrange
        var (setup, characterId, cardId) = CreateCharacter();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        var targetAbility = RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.CannotDigivolve,
            (_, _, _, _, _, _) => 1);

        RegisterAppliedEffect(
            abilityService,
            cardId,
            characterId,
            AppliedEffect.ImmuneToEffect,
            null);

        // Act
        var applicableAbilities = appliedEffectService
            .GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();

        // Assert - an immunity with no resolved value does not suppress the ability.
        Assert.Contains(targetAbility, applicableAbilities);
    }
    
    private static (PuzzleHandlerMockCreation Setup, GameCharacterId CharacterId, GameCardId CardId) CreateCharacter()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        var card = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };

        var cardId = puzzleHandler.AddCardToLocation(
            player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(
            player, cardId, Location.BattleArea);

        return (setup, characterId, cardId);
    }

    private static AbilityId RegisterAppliedEffect(
        IAbilityService abilityService,
        GameCardId sourceCard,
        GameCharacterId handler,
        AppliedEffect effect,
        ValueFunc? value,
        AbilityTypeModifier modifier = AbilityTypeModifier.None)
    {
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);

        if (effect is AppliedEffect.ImmuneToEffect || modifier != AbilityTypeModifier.None)
        {
            abilityService.SetAbilityTypeModifier(abilityId, modifier);
        }

        abilityService.SetEffect(abilityId, effect);
        if (value is not null)
        {
            abilityService.SetValue(abilityId, value);
        }
        
        abilityService.RegisterAbility(abilityId, handler);

        return abilityId;
    }
}