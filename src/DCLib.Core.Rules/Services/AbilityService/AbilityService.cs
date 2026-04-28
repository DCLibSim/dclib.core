namespace DCLib.Core.Rules.Services.AbilityService;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.AbilityRepository.Models;
using DCLib.Core.Rules.Repositories.AbilityStackRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;

internal sealed partial class AbilityService : IAbilityService, IAbilityStackService
{
    private readonly IAbilityRepository abilityRepository;

    private readonly IAbilityStackRepository abilityStackRepository;

    private readonly IGameFieldRepository gameFieldRepository;

    private readonly IGameStateRepository gameStateRepository;

    private readonly IGameCharacterRepository gameCharacterRepository;

    /// <summary>
    /// An ordered list of abilities that tell us what abilities are still pending resolution,
    /// and are mid-activation.
    /// </summary>
    private readonly LinkedList<AbilityId> activatingEffects = new();

    public AbilityService(
        IAbilityRepository abilityRepository,
        IAbilityStackRepository abilityStackRepository,
        IGameFieldRepository gameFieldRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameStateRepository gameStateRepository)
    {
        this.abilityRepository = abilityRepository;
        this.abilityStackRepository = abilityStackRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameStateRepository = gameStateRepository;
    }

    private bool AbilityHandlerIsInCorrectLocation(RegisteredAbility ability)
    {
        return ability.Handler
            .Match(
                c => (gameFieldRepository.GetCardLocation(c) & ability.Location) > 0,
                i => (gameFieldRepository.GetCharacterLocation(i) & ability.Location) > 0,
                _ => true
            );
    }

    private Player GetHandlerPlayer(RegisteredAbility ability)
    {
        ArgumentNullException.ThrowIfNull(ability);

        // Get the player that will handle the ability depending on what it's assigned to.
        return ability.Handler
            .Match(
                c => gameFieldRepository.GetCardController(c)!.Value,
                onCharacter: i => gameFieldRepository.GetCharacterController(i)!.Value,
                p => p);
    }

    private static (HandlerEffectGroup? HandlerGroup, GlobalEffectGroup? GlobalGroup, int Count, ResetEvent ResetEvent) GetAbilityActivationCountInformation(RegisteredAbility ability)
    {
        if (ability.ActivationLimit is null)
        {
            return ability.AbilityType switch
            {
                AbilityType.Immediate => throw new InvalidOperationException("All immediate abilities should have a corresponding activation limit."),
                _ => (HandlerGroup: null, GlobalGroup: null, Count: 0, ResetEvent: ResetEvent.None)
            };
        }

        if (!string.IsNullOrWhiteSpace(value: ability.ActivationLimit.SetId))
        {
            return (
                HandlerGroup: null,
                GlobalGroup: new(SetId: ability.ActivationLimit.SetId, Group: ability.ActivationLimit.Group),
                Count: (int) ability.ActivationLimit.Count,
                ResetEvent: GetResetEvent(resetType: ability.ActivationLimit.ResetType));
        }

        return (
            HandlerGroup: new HandlerEffectGroup(ability.Handler, ability.ActivationLimit.Group),
            GlobalGroup: null,
            Count: (int) ability.ActivationLimit.Count,
            ResetEvent: GetResetEvent(resetType: ability.ActivationLimit.ResetType));

        static ResetEvent GetResetEvent(AbilityCountResetType resetType)
        {
            return resetType switch
            {
                AbilityCountResetType.Turn => ResetEvent.TurnEnd,
                AbilityCountResetType.Game => ResetEvent.LeaveZone,
                AbilityCountResetType.ImmediateTriggerResolved => ResetEvent.ImmediateTriggerEnd,
                AbilityCountResetType.TriggerResolved => ResetEvent.StackResolved,
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(resetType), actualValue: resetType, message: null)
            };
        }
    }

     private Player? GetReasonPlayer(EventProperties eventProperties)
     {
         if (!eventProperties.ReasonAbility.HasValue)
         {
             return eventProperties.ReasonPlayer;
         }

         var ability = abilityRepository.GetRegisteredAbilityById(eventProperties.ReasonAbility.Value);
         if (ability is null)
         {
             // If the reason ability doesn't exist, return the reason player instead
             return eventProperties.ReasonPlayer;
         }

         return GetHandlerPlayer(ability);
     }
 }
