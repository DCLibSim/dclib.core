namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.DerivedAbilityServices.GrantedRegistration;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Source-property scenarios approved by the developer: source card types must be
/// observable through the ability service and remain consistent with live character state.
/// </summary>
public sealed class SourcePropertyCheckerShould
{
    [Theory]
    [InlineData(CardTypes.Digimon)]
    [InlineData(CardTypes.Tamer)]
    [InlineData(CardTypes.DigiEgg)]
    [InlineData(CardTypes.Option)]
    public void ReportTheSourceCardTypeForEachCardKind(CardTypes cardType)
    {
        // Requirement: source type checks cover Digimon, Tamer, Digi-Egg, and Option sources.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, cardType, Location.Hand);
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);

        // Register through the public AbilityService path, as authored abilities do.
        abilityService.RegisterAbility(abilityId, sourceCard);

        var sourceTypes = abilityService.GetSourceCardTypes(abilityId);

        Assert.True(sourceTypes.HasFlag(cardType));
    }

    [Fact]
    public void PreserveAuthoredCharacterSourceTypesFromEffectiveRegistrationState()
    {
        // Requirement: authored character source properties are captured after currently
        // applicable type effects are considered, while a character query remains live.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);
        var typeEffectActive = true;

        RegisterSelfCardTypeEffect(
            abilityService,
            sourceCard,
            character,
            CardTypes.Tamer,
            () => typeEffectActive);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.True(characterService.IsTamer(characterService.GetCharacter(character)!));

        // The authored ability is sourced from the character and is intentionally not marked
        // Granted. Its source state is the effective state at registration time.
        var authoredAbility = abilityService.CreateAbility(character);
        abilityService.SetAbilityType(authoredAbility, AbilityType.Manual);
        abilityService.RegisterAbility(authoredAbility, character);

        typeEffectActive = false;
        gameStateService.SetMemory(player, gameStateService.GetMemory(player) + 1);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.False(characterService.IsTamer(characterService.GetCharacter(character)!));
        Assert.True(abilityService.GetSourceCardTypes(authoredAbility).HasFlag(CardTypes.Tamer));
    }

    [Fact]
    public void ApplyOpponentDigimonTypeEffectOnlyAfterItsImmunityStopsApplying()
    {
        // Requirement: a character immune to opponent Digimon effects rejects that
        // type effect, and the same effect applies after the immunity stops applying.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var player = new Player(0);
        var opponent = Player.InvertPlayer(player);

        var protectedCard = AddCard(setup, opponent, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var protectedCharacter = setup.PuzzleHandler.CreateCharacterOnField(
            opponent, protectedCard, Location.BattleArea);

        var digimonSource = AddCard(setup, player, CardTypes.Digimon, Location.Hand);
        var immunityActive = true;

        var immunityAbility = abilityService.CreateAbility(protectedCard);
        abilityService.SetAbilityType(immunityAbility, AbilityType.Continuous);
        abilityService.SetEffect(immunityAbility, AppliedEffect.ImmuneToEffect);
        abilityService.SetCondition(immunityAbility, (_, _, _, _, _, _, _) => immunityActive);
        abilityService.SetValue(immunityAbility, (_, _, _, _, targetAbility, _) =>
            targetAbility.HasValue
            && abilityService.GetHandlerPlayer(targetAbility.Value) != opponent
            && abilityService.GetSourceCardTypes(targetAbility.Value).HasFlag(CardTypes.Digimon)
                ? 1
                : 0);
        abilityService.RegisterAbility(immunityAbility, protectedCharacter);

        var digimonTypeEffect = RegisterOpponentTypeEffect(
            abilityService, digimonSource, protectedCharacter, CardTypes.Tamer);
        appliedEffectService.GetActiveContinuousAbilities();

        var character = characterService.GetCharacter(protectedCharacter)!;
        Assert.False(characterService.IsTamer(character));
        Assert.DoesNotContain(
            digimonTypeEffect,
            appliedEffectService.GetAppliedEffectsForCharacter(protectedCharacter, AppliedEffect.AddCardTypes)
                .Select(ability => ability.AbilityIdentifier));

        // When the immunity stops applying, the same Digimon effect is applied immediately.
        immunityActive = false;
        gameStateService.SetMemory(player, gameStateService.GetMemory(player) + 1);
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.Contains(
            digimonTypeEffect,
            appliedEffectService.GetAppliedEffectsForCharacter(protectedCharacter, AppliedEffect.AddCardTypes)
                .Select(ability => ability.AbilityIdentifier));
        Assert.True(characterService.IsTamer(characterService.GetCharacter(protectedCharacter)!));
    }

    [Fact]
    public void IsolateCloneIdentifiersAndRegistrationDetails()
    {
        // Requirement: copied abilities use an independent identifier and do not share
        // the authored ability's source-details record.
        var scenario = CreateCopiedAbilityScenario();

        Assert.NotEqual(scenario.AuthoredAbility, scenario.CopiedAbility);
        Assert.NotNull(scenario.AbilityRepository.GetSourceDetails(scenario.AuthoredAbility));
        Assert.Null(scenario.AbilityRepository
            .GetRegisteredAbilityById(scenario.CopiedAbility)!.SourceDetails);
    }

    [Fact]
    public void KeepCopiedAbilitySourcePropertiesLiveWithItsHandlingCharacter()
    {
        // Requirement: a copied ability's source properties follow effective character
        // state rather than freezing the source card's printed type.
        var scenario = CreateCopiedAbilityScenario();

        Assert.True(scenario.AbilityService.GetSourceCardTypes(scenario.CopiedAbility)
            .HasFlag(CardTypes.Tamer));

        scenario.SetTypeEffectActive(false);
        scenario.GameStateService.SetMemory(
            scenario.Player, scenario.GameStateService.GetMemory(scenario.Player) + 1);
        scenario.AppliedEffectService.GetActiveContinuousAbilities();

        Assert.False(scenario.CharacterService.IsTamer(
            scenario.CharacterService.GetCharacter(scenario.Character)!));
        Assert.False(scenario.AbilityService.GetSourceCardTypes(scenario.CopiedAbility)
            .HasFlag(CardTypes.Tamer));
    }

    [Fact]
    public void UnregisterAndRestoreCopiedAbilitiesWhenTheirSourceEffectChanges()
    {
        // Requirement: a copied grant is removed when its continuous source stops
        // applying and is supplied again when the source becomes active.
        var scenario = CreateCopiedAbilityScenario();

        scenario.SetCopyEffectActive(false);
        scenario.GameStateService.SetMemory(
            scenario.Player, scenario.GameStateService.GetMemory(scenario.Player) + 1);
        scenario.AppliedEffectService.GetActiveContinuousAbilities();
        Assert.Null(scenario.AbilityRepository.GetRegisteredAbilityById(scenario.CopiedAbility));

        scenario.SetCopyEffectActive(true);
        scenario.GameStateService.SetMemory(
            scenario.Player, scenario.GameStateService.GetMemory(scenario.Player) + 1);
        scenario.AppliedEffectService.GetActiveContinuousAbilities();
        Assert.Contains(
            scenario.QueryAbilityService.GetAbilitiesRegisteredToHandler(scenario.Character),
            ability => ability.OriginalSource == scenario.SourceCard
                       && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));
    }

    [Fact]
    public void ReactivateDuplicateWhenItsAbilityTypeModifierChanges()
    {
        // Requirement: when a DuplicateAsStackAbility source changes the copied
        // modifier, the existing copy is reactivated to match its new stack position.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var moveZoneService = setup.GetRequiredService<DCLib.Core.Rules.AtomicActions.Move.MoveZoneService>();
        var player = new Player(0);

        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(
            player, sourceCard, Location.BattleArea);
        var originalAbility = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(originalAbility, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(originalAbility, AbilityTypeModifier.Character);
        abilityService.SetLocation(originalAbility, Location.BattleArea);
        abilityService.RegisterAbility(originalAbility, sourceCard);

        var copyAbility = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(copyAbility, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbility, AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbility, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbility, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(copyAbility, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbility, (_, _, _, _, _, _) => 1);
        abilityService.SetCondition(copyAbility, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbility, (_, card, _, _, _) => card == sourceCard);
        abilityService.RegisterAbility(copyAbility, character);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Contains(
            queryAbilityService.GetAbilitiesRegisteredToHandler(character),
            ability => ability.OriginalSource == sourceCard
                       && ability.AbilityIdentifier != originalAbility
                       && ability.AbilityIdentifier != copyAbility
                       && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Character));

        // Moving a new card onto the source character changes the original ability's
        // valid stack modifier from Character to Inherited via MoveZoneService.
        var newTopCard = AddCard(setup, player, CardTypes.Digimon, Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(character)!,
            cardQueryService.GetCardById(newTopCard)));
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Contains(
            queryAbilityService.GetAbilitiesRegisteredToHandler(character),
            ability => ability.OriginalSource == sourceCard
                       && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));
    }

    [Fact]
    public void RouteAuthoredRegistrationThroughAbilityServiceAndKeepSourceDetailsSeparate()
    {
        // Requirement: authored registration reaches the registration service through the
        // public AbilityService, which records source details on that registered ability.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.Hand);
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);

        abilityService.RegisterAbility(abilityId, sourceCard);

        Assert.NotNull(abilityRepository.GetSourceDetails(abilityId));
        Assert.True(abilityService.GetSourceCardTypes(abilityId).HasFlag(CardTypes.Digimon));
    }

    [Fact]
    public async Task TreatPlayerAsASourceWithoutCardProperties()
    {
        // Requirement: an ability sourced from a player has no card type, name, or trait
        // properties, even though its creation occurs while a card ability is activating.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var activateService = setup.GetRequiredService<DCLib.Core.Rules.DerivedAbilityServices.Activate.IAbilityActivateService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);
        AbilityId? playerSourceAbility = null;

        var creatingAbility = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(creatingAbility, AbilityType.Manual);
        abilityService.SetLocation(creatingAbility, Location.BattleArea);
        abilityService.SetActivation(creatingAbility, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(creatingAbility, (_, activatingPlayer, _, _, _, _, _) =>
        {
            var created = abilityService.CreateAbility(activatingPlayer);
            abilityService.SetAbilityType(created, AbilityType.Manual);
            abilityService.SetAbilityTypeModifier(created, AbilityTypeModifier.Player);
            abilityService.RegisterAbility(created, activatingPlayer);
            playerSourceAbility = created;
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(creatingAbility, character);

        var activated = await activateService.ActivateAbility(
            queryAbilityService.GetRegisteredAbilityById(creatingAbility));

        Assert.True(activated);
        Assert.True(playerSourceAbility.HasValue);
        var sourceTypes = abilityService.GetSourceCardTypes(playerSourceAbility!.Value);
        Assert.False(sourceTypes.HasFlag(CardTypes.Digimon));
        Assert.False(sourceTypes.HasFlag(CardTypes.Tamer));
        Assert.False(sourceTypes.HasFlag(CardTypes.DigiEgg));
        Assert.False(sourceTypes.HasFlag(CardTypes.Option));
        Assert.Empty(abilityService.GetSourceNames(playerSourceAbility.Value));
        Assert.Empty(abilityService.GetSourceTraits(playerSourceAbility.Value));
    }

    [Fact]
    public void FinishSourceRegistrationDuringEffectEvaluationWithoutPartialSourceReads()
    {
        // Requirement: an authored ability may register while a type effect is being
        // evaluated; re-entry must finish with complete effective source properties.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);
        AbilityId? registeredDuringEvaluation = null;
        var registrationStarted = false;
        var sourceTypesReadDuringRegistration = CardTypes.Unknown;

        var typeEffect = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(typeEffect, AbilityType.Continuous);
        abilityService.SetEffect(typeEffect, AppliedEffect.AddCardTypes);
        abilityService.SetValue(typeEffect, (_, _, _, _, _, _) =>
        {
            if (!registrationStarted)
            {
                registrationStarted = true;
                var authored = abilityService.CreateAbility(character);
                abilityService.SetAbilityType(authored, AbilityType.Manual);
                abilityService.RegisterAbility(authored, character);
                registeredDuringEvaluation = authored;
                sourceTypesReadDuringRegistration = abilityService.GetSourceCardTypes(authored);
            }

            return (int)CardTypes.Tamer;
        });
        abilityService.RegisterAbility(typeEffect, character);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.True(characterService.IsTamer(characterService.GetCharacter(character)!));
        Assert.True(registeredDuringEvaluation.HasValue);
        Assert.True(sourceTypesReadDuringRegistration.HasFlag(CardTypes.Tamer));
        Assert.True(abilityService.GetSourceCardTypes(registeredDuringEvaluation!.Value).HasFlag(CardTypes.Tamer));
    }

    [Fact]
    public async Task ObserveContinuousTypeUpdateDuringAbilityActivation()
    {
        // Requirement: continuous state changes made during an operation are visible
        // immediately to a source-property query in that same activation.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var activateService = setup.GetRequiredService<DCLib.Core.Rules.DerivedAbilityServices.Activate.IAbilityActivateService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);
        var typeEffectActive = false;
        var observedDuringActivation = false;
        RegisterSelfCardTypeEffect(
            abilityService, sourceCard, character, CardTypes.Tamer, () => typeEffectActive);

        var updateAbility = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(updateAbility, AbilityType.Manual);
        abilityService.SetLocation(updateAbility, Location.BattleArea);
        abilityService.SetActivation(updateAbility, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(updateAbility, (_, activatingPlayer, _, _, _, _, _) =>
        {
            typeEffectActive = true;
            gameStateService.SetMemory(
                activatingPlayer, gameStateService.GetMemory(activatingPlayer) + 1);
            appliedEffectService.GetActiveContinuousAbilities();
            observedDuringActivation = characterService.IsTamer(
                characterService.GetCharacter(character)!);
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(updateAbility, character);
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.False(characterService.IsTamer(characterService.GetCharacter(character)!));

        var activated = await activateService.ActivateAbility(
            queryAbilityService.GetRegisteredAbilityById(updateAbility));

        Assert.True(activated);
        Assert.True(observedDuringActivation);
        Assert.True(characterService.IsTamer(characterService.GetCharacter(character)!));
    }

    [Fact]
    public async Task FreezeAppliedSourceTypesWhenTheCharacterIsRemoved()
    {
        // Requirement: removal freezes an already-applied continuous type effect for
        // deletion-time processing even if its condition would later stop applying.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var moveZoneService = setup.GetRequiredService<DCLib.Core.Rules.AtomicActions.Move.MoveZoneService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);
        var typeEffectActive = true;
        var typeEffect = RegisterSelfCardTypeEffect(
            abilityService, sourceCard, character, CardTypes.Tamer, () => typeEffectActive);
        appliedEffectService.GetActiveContinuousAbilities();

        var ability = abilityService.CreateAbility(character);
        abilityService.SetAbilityType(ability, AbilityType.Manual);
        abilityService.RegisterAbility(ability, character);
        Assert.True(abilityService.GetSourceCardTypes(ability).HasFlag(CardTypes.Tamer));

        // Deletion uses MoveZoneService; the character and its already-applied state
        // remain available while removal is being resolved.
        await moveZoneService.DeleteCharacters(
            [characterService.GetCharacter(character)], Reason.Rule);
        typeEffectActive = false;
        gameStateService.SetMemory(player, gameStateService.GetMemory(player) + 1);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Contains(
            typeEffect,
            appliedEffectService.GetAppliedEffectsForCharacter(character, AppliedEffect.AddCardTypes)
                .Select(effect => effect.AbilityIdentifier));
        Assert.True(characterService.IsTamer(characterService.GetCharacter(character)!));
        Assert.True(abilityService.GetSourceCardTypes(ability).HasFlag(CardTypes.Tamer));
    }

    [Fact]
    public void ConvergeChainedGrantedAbilitiesToTheirFixedPoint()
    {
        // Requirement: a grant that creates a second grant is resolved through the
        // full chain in one applied-effect refresh, without partial handler reads.
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var player = new Player(0);
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);

        // These unregistered abilities are static grant templates. LabelObject is
        // reference metadata, not an in-game mutation, so it is seeded in the repository.
        var secondTemplate = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(secondTemplate, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(secondTemplate, AbilityTypeModifier.Granted);

        var firstTemplate = CreateGrantTemplate(
            abilityService, sourceCard, character, AbilityTypeModifier.Granted);
        abilityRepository.SetLabelObject(firstTemplate, secondTemplate.ToGuid());

        var rootGrant = CreateGrantTemplate(
            abilityService, sourceCard, character, AbilityTypeModifier.Granted);
        abilityRepository.SetLabelObject(rootGrant, firstTemplate.ToGuid());
        abilityService.RegisterAbility(rootGrant, character);

        // The root creates the first continuous grant, which in turn creates the manual
        // grant. The applied-effect service must iterate until no further grant appears.
        gameStateService.SetMemory(player, gameStateService.GetMemory(player) + 1);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Contains(
            queryAbilityService.GetAbilitiesRegisteredToHandler(character, AbilityType.Continuous),
            ability => ability.AbilityIdentifier != rootGrant
                       && ability.Effect == AppliedEffect.GrantAbilities
                       && ability.AbilityType == AbilityType.Continuous);
        Assert.Contains(
            queryAbilityService.GetAbilitiesRegisteredToHandler(character, AbilityType.Manual),
            ability => ability.AbilityType == AbilityType.Manual
                       && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted));
    }

    private static CopyScenario CreateCopiedAbilityScenario()
    {
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var moveZoneService = setup.GetRequiredService<DCLib.Core.Rules.AtomicActions.Move.MoveZoneService>();
        var player = new Player(0);

        // Build the stack through PuzzleHandler and MoveZoneService.
        var sourceCard = AddCard(setup, player, CardTypes.Digimon, Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(player, sourceCard, Location.BattleArea);
        var copierCard = AddCard(setup, player, CardTypes.Digimon, Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(character)!,
            cardQueryService.GetCardById(copierCard)));

        // The source ability is authored on the under-card. DuplicateAsStackAbility
        // creates its copied instance on the character using the Inherited modifier.
        var authoredAbility = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(authoredAbility, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(authoredAbility, AbilityTypeModifier.Character);
        abilityService.SetLocation(authoredAbility, Location.BattleArea);
        abilityService.RegisterAbility(authoredAbility, sourceCard);

        var typeEffectActive = true;
        RegisterSelfCardTypeEffect(
            abilityService, sourceCard, character, CardTypes.Tamer, () => typeEffectActive);

        var copyEffectActive = true;
        var copyModifier = AbilityTypeModifier.Inherited;
        var copyAbility = abilityService.CreateAbility(copierCard);
        abilityService.SetAbilityType(copyAbility, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbility, AbilityTypeModifier.Character);
        abilityService.SetLocation(copyAbility, Location.BattleArea | Location.TopCard);
        abilityService.SetTargetLocation(copyAbility, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbility, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbility, (_, _, _, _, _, _) => (int)copyModifier);
        abilityService.SetCondition(copyAbility, (_, _, _, _, _, _, _) => copyEffectActive);
        abilityService.SetTarget(copyAbility, (_, card, _, _, _) => card == sourceCard);
        abilityService.RegisterAbility(copyAbility, copierCard);
        appliedEffectService.GetActiveContinuousAbilities();

        var copiedAbility = queryAbilityService.GetAbilitiesRegisteredToHandler(character)
            .Single(ability => ability.OriginalSource == sourceCard
                               && ability.AbilityIdentifier != authoredAbility
                               && ability.AbilityIdentifier != copyAbility
                               && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));

        return new CopyScenario(
            abilityService,
            abilityRepository,
            appliedEffectService,
            gameStateService,
            queryAbilityService,
            characterService,
            player,
            sourceCard,
            character,
            authoredAbility,
            copiedAbility.AbilityIdentifier,
            value => typeEffectActive = value,
            value => copyEffectActive = value,
            value => copyModifier = value);
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        // The source-registration service is currently absent from the production
        // service collection. Register it in this focused test composition so the
        // end-to-end scenarios can exercise AbilityService without changing production.
        var setup = PuzzleHandlerMockCreation.Create(services =>
            services.AddScoped<IAbilityGrantRegistrationService, AbilityGrantRegistrationService>());
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static GameCardId AddCard(
        PuzzleHandlerMockCreation setup,
        Player player,
        CardTypes cardType,
        Location location)
    {
        return setup.PuzzleHandler.AddCardToLocation(player, new Card
        {
            SetId = $"SOURCE-{cardType}",
            CardType = cardType,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 0,
            Dp = cardType == CardTypes.Digimon ? 1000 : -1,
        }, location);
    }

    private static AbilityId RegisterSelfCardTypeEffect(
        IAbilityService abilityService,
        GameCardId sourceCard,
        GameCharacterId character,
        CardTypes addedType,
        Func<bool> isActive)
    {
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, AppliedEffect.AddCardTypes);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => isActive());
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => (int)addedType);
        abilityService.RegisterAbility(abilityId, character);
        return abilityId;
    }

    private static AbilityId CreateGrantTemplate(
        IAbilityService abilityService,
        GameCardId sourceCard,
        GameCharacterId targetCharacter,
        AbilityTypeModifier modifier)
    {
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(abilityId, modifier);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetTargetLocation(abilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(abilityId, AppliedEffect.GrantAbilities);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (_, _, character, _, _) => character == targetCharacter);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        return abilityId;
    }

    private static AbilityId RegisterOpponentTypeEffect(
        IAbilityService abilityService,
        GameCardId sourceCard,
        GameCharacterId targetCharacter,
        CardTypes addedType,
        Func<bool>? isActive = null)
    {
        var abilityId = abilityService.CreateAbility(sourceCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetTargetLocation(abilityId, Location.Unknown, Location.BattleArea);
        abilityService.SetEffect(abilityId, AppliedEffect.AddCardTypes);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => isActive?.Invoke() ?? true);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => (int)addedType);
        abilityService.SetTarget(abilityId, (_, _, character, _, _) => character == targetCharacter);
        abilityService.RegisterAbility(abilityId, sourceCard);
        return abilityId;
    }

    private sealed record CopyScenario(
        IAbilityService AbilityService,
        IAbilityRepository AbilityRepository,
        IAppliedEffectService AppliedEffectService,
        IGameStateService GameStateService,
        IQueryAbilityService QueryAbilityService,
        IQueryCharacterService CharacterService,
        Player Player,
        GameCardId SourceCard,
        GameCharacterId Character,
        AbilityId AuthoredAbility,
        AbilityId CopiedAbility,
        Action<bool> SetTypeEffectActive,
        Action<bool> SetCopyEffectActive,
        Action<AbilityTypeModifier> SetCopyModifier);
}
