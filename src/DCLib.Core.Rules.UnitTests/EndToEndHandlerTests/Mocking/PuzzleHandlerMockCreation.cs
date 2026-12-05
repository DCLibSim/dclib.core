namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

using Abstractions.Exceptions;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.PublicServices;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.ServiceCollectionExtensions;
using GameHandlers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

/// <summary>
/// Factory service for creating a PuzzleHandler with mocked game message service for unit tests.
/// </summary>
internal sealed class PuzzleHandlerMockCreation
{
    private PuzzleHandlerMockCreation(
        IServiceProvider serviceProvider,
        IGameMessageService mockGameMessageService,
        PuzzleHandler puzzleHandler)
    {
        ServiceProvider = serviceProvider;
        MockGameMessageService = mockGameMessageService;
        PuzzleHandler = puzzleHandler;
    }

    private IServiceProvider ServiceProvider { get; }

    public IGameMessageService MockGameMessageService { get; }

    public PuzzleHandler PuzzleHandler { get; }

    public T GetRequiredService<T>() where T : notnull
    {
        return this.ServiceProvider.GetRequiredService<T>();
    }

    public AbilityId CreateDigivolveAbility(
        GameCardId digivolutionCardId,
        int memoryCost = 1,
        TargetFunc? target = null,
        AbilityTypeModifier abilityTypeModifier = AbilityTypeModifier.None,
        TriggerEvent triggerEvent = TriggerEvent.Digivolved,
        Reason reasonModifier = Reason.NormalDigivolve,
        ConditionFunc? condition = null)
    {
        var abilityService = this.GetRequiredService<IAbilityService>();
        var moveZoneService = this.GetRequiredService<MoveZoneService>();
        var gameCardRepository = this.GetRequiredService<IGameCardRepository>();
        var gameCharacterRepository = this.GetRequiredService<IGameCharacterRepository>();
        var appliedEffectService = this.GetRequiredService<IAppliedEffectService>();

        var abilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Procedure);
        abilityService.SetAbilityTypeModifier(abilityId, abilityTypeModifier);
        abilityService.SetEvent(abilityId, triggerEvent);
        abilityService.SetReasonModifier(abilityId, reasonModifier | Reason.Digivolve);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetTargetLocation(abilityId, Location.BattleArea | Location.BreedingArea, Location.Unknown);
        abilityService.SetCondition(abilityId, condition ?? ((_, _, _, _, _, _, _) => true));
        abilityService.SetTarget(abilityId, ((self, card, character, player, targetEffect) =>
        {
            if (!character.HasValue)
            {
                return false;
            }
            
            // Make sure that the cannnot digivolve effect is not applied on the character.
            return appliedEffectService.GetLastAppliedEffectsForCharacter(character.Value, AppliedEffect.CannotDigivolve) is null
                && (target is null || target(self, card, character, player, targetEffect));
        }));
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => memoryCost);

        abilityService.SetOperation(abilityId, (_, user, _, targetCharacters, _, _, _) =>
        {
            var targetIds = targetCharacters.ToArray();
            if (targetIds.Length != 1)
            {
                return Task.FromResult(0);
            }

            var digivolutionCard = gameCardRepository.Get(digivolutionCardId)
                ?? throw new InvalidGameStateException($"Digivolution card {digivolutionCardId} was not found.");
            var targetCharacter = gameCharacterRepository.Get(targetIds[0])
                ?? throw new InvalidGameStateException($"Target character {targetIds[0]} was not found.");

            if (appliedEffectService.GetAppliedEffectsForCharacter(targetCharacter.CharacterIdentifier, AppliedEffect.CannotDigivolve).Any())
            {
                return Task.FromResult(0);
            }

            if (!moveZoneService.DigivolveCharacter(targetCharacter, digivolutionCard))
            {
                return Task.FromResult(0);
            }

            moveZoneService.DrawCards(user, 1);
            return Task.FromResult(1);
        });

        abilityService.RegisterAbility(abilityId, digivolutionCardId);
        return abilityId;
    }

    public AbilityId CreateLinkAbility(GameCardId linkedCardId, int memoryCost = 0, TargetFunc? target = null)
    {
        var abilityService = this.GetRequiredService<IAbilityService>();
        var moveZoneService = this.GetRequiredService<MoveZoneService>();
        var gameCardRepository = this.GetRequiredService<IGameCardRepository>();
        var gameCharacterRepository = this.GetRequiredService<IGameCharacterRepository>();
        var queryCharacterService = this.GetRequiredService<IQueryCharacterService>();

        var abilityId = abilityService.CreateAbility(linkedCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Procedure);
        abilityService.SetEvent(abilityId, TriggerEvent.Linked);
        abilityService.SetReasonModifier(abilityId, Reason.None);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetTargetLocation(abilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (self, cardId, characterId, player, targetAbility) =>
            characterId.HasValue
            && gameCharacterRepository.Get(characterId.Value) is { } character
            && !queryCharacterService.IsTamer(character)
            && (target is null || target(self, cardId, characterId, player, targetAbility)));
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => memoryCost);
        abilityService.SetOperation(abilityId, (_, _, _, targetCharacters, _, _, _) =>
        {
            if (targetCharacters.Count() != 1)
            {
                return Task.FromResult(0);
            }

            var linkedCard = gameCardRepository.Get(linkedCardId)
                ?? throw new InvalidOperationException($"Link card {linkedCardId} was not found.");
            var character = gameCharacterRepository.Get(targetCharacters.First())
                ?? throw new InvalidOperationException($"Target character {targetCharacters.First()} was not found.");
            var maximumLinks = queryCharacterService.GetMaximumLinks(character);

            if (maximumLinks <= 0)
            {
                return Task.FromResult(0);
            }

            while (character.LinkedCards.Count >= maximumLinks)
            {
                var cardToTrash = character.LinkedCards.First();
                if (moveZoneService.TrashCards(
                        [gameCardRepository.Get(cardToTrash)
                         ?? throw new InvalidOperationException($"Linked card {cardToTrash} was not found.")]) != 1)
                {
                    return Task.FromResult(0);
                }
            }

            return Task.FromResult(moveZoneService.LinkCardsToCharacter([linkedCard], character));
        });

        abilityService.RegisterAbility(abilityId, linkedCardId);
        return abilityId;
    }

    public void ChooseProcedureActionOnce(
        Action<IEnumerable<IGameStateAction>> captureActions,
        AbilityId? procedureAbilityId = null)
    {
        var chooseProcedure = true;
        this.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToArray();
                captureActions(actions);
                if (chooseProcedure)
                {
                    var procedureAction = actions
                        .OfType<ProcedureCardAction>()
                        .FirstOrDefault(action => !procedureAbilityId.HasValue || action.ProcedureAbilityId == procedureAbilityId.Value);
                    if (procedureAction is not null)
                    {
                        chooseProcedure = false;
                        return procedureAction;
                    }
                }

                return actions.First();
            });
    }

    public void CaptureOpenGameStateActionsOnce(Action<IEnumerable<IGameStateAction>> captureActions)
    {
        this.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToArray();
                captureActions(actions);
                return actions.FirstOrDefault(action => action is PassTurnAction) ?? actions.First();
            });
    }

    /// <summary>
    /// Creates a new PuzzleHandler with a mocked IGameMessageService and all required dependencies.
    /// </summary>
    public static PuzzleHandlerMockCreation Create()
    {
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService, null);
        var puzzleHandler = new PuzzleHandler(
            serviceProvider,
            mockGameMessageService);

        return new PuzzleHandlerMockCreation(serviceProvider, mockGameMessageService, puzzleHandler);
    }

    /// <summary>
    /// Creates a new PuzzleHandler with a custom mocked IGameMessageService and all required dependencies.
    /// </summary>
    public static PuzzleHandlerMockCreation Create(IGameMessageService customMockGameMessageService)
    {
        var serviceProvider = RegisterServices(customMockGameMessageService, null);
        var puzzleHandler = new PuzzleHandler(
            serviceProvider,
            customMockGameMessageService);

        return new PuzzleHandlerMockCreation(serviceProvider, customMockGameMessageService, puzzleHandler);
    }

    /// <summary>
    /// Creates a PuzzleHandler with additional test-only service registrations.
    /// </summary>
    public static PuzzleHandlerMockCreation Create(Action<IServiceCollection> configureServices)
    {
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService, configureServices);
        var puzzleHandler = new PuzzleHandler(
            serviceProvider,
            mockGameMessageService);

        return new PuzzleHandlerMockCreation(serviceProvider, mockGameMessageService, puzzleHandler);
    }

    private static IServiceProvider RegisterServices(
        IGameMessageService mockGameMessageService,
        Action<IServiceCollection>? configureServices)
    {
        var services = new ServiceCollection();
        services.RegisterPuzzleHandler();
        services.RegisterPublicApiServices();
        services.AddSingleton(mockGameMessageService);
        configureServices?.Invoke(services);

        return services.BuildServiceProvider();
    }
}