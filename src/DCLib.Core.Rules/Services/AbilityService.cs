namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using Repositories.AbilityRepository;
using Repositories.AbilityRepository.Models;
using Repositories.AbilityStackRepository;
using Repositories.AbilityStackRepository.Models;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal sealed class AbilityService : IAbilityService, IAbilityStackService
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

    public bool ActivateAbility(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
        return ActivateAbility(ability);
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
        if (ability.AbilityType is not AbilityType.Triggered)
        {
            return false;
        }

        // Attempt to remove the ability from the stack if it exists on the most recent stack.
        if (!abilityStackRepository.RemoveTriggeredAbility(abilityId))
        {
            return false;
        }

        // Regardless of whether the activation was successful, the ability was successfully popped
        // from the stack.
        ActivateAbility(ability);
        return true;
    }

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties)
    {
        var abilities = abilityRepository.GetTriggeredAbilitiesByEvent(properties.TriggerEvent);
        var abilitiesTriggered = new List<AbilityId>();
        var triggerCluster = new TriggerCluster();
        foreach (var ability in abilities)
        {
            // Check ability's handler is in the correct location.
            if (ability.Location is not Location.Unknown && !ability.Handler.Match(
                    onCard: c => (gameFieldRepository.GetCardLocation(c) & ability.Location) > 0,
                    onCharacter: i => (gameFieldRepository.GetCharacterLocation(i) & ability.Location) > 0,
                    onPlayer: p => false))
            {
                continue;
            }

            // Check if the ability fulfils its conditions.
            var handlerPlayer = GetHandlerPlayer(ability);
            var success = ability.Condition(
                ability: ability.AbilityIdentifier,
                user: handlerPlayer,
                targetCards: properties.TargetCards,
                targetCharacters: properties.TargetCharacters,
                targetPlayer: properties.TargetPlayer,
                triggerEvent: properties.TriggerEvent,
                reasonAbility: properties.ReasonAbility.HasValue ? properties.ReasonAbility : null,
                reasonPlayer: GetReasonPlayer(properties));
            if (!success)
            {
                continue;
            }

            abilitiesTriggered.Add(ability.AbilityIdentifier);
            var turnPlayer = gameStateRepository.GetTurnPlayer();
            if (turnPlayer == handlerPlayer)
            {
                triggerCluster.TurnPlayerAbilities.Add(new(ability, properties));
            }
            else
            {
                triggerCluster.OpponentAbilities.Add(new(ability, properties));
            }
        }

        abilityStackRepository.AddToNextTriggerCluster(triggerCluster);
        return abilitiesTriggered;
    }

    public bool AddTriggerClusterToAbilityStack()
    {
        return abilityStackRepository.AddTriggerClusterToAbilityStack();
    }

    public AbilityId CreateAbility(GameCardId source, AbilityHandler handler)
    {
        var abilityId = abilityRepository.CreateAbility(source);
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    public AbilityId CreateAbility(AbilityHandler source, AbilityHandler handler, GameCardId originalSource)
    {
        var abilityId = abilityRepository.CreateAbility(source, originalSource);
        abilityRepository.RegisterAbility(abilityId, handler);
        return abilityId;
    }

    public AbilityId? GetCurrentActivatingAbility()
    {
        return activatingEffects.LastOrDefault();
    }

    public StringIdentifier? GetAbilityDescription(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.Description;
    }

    public GameCardId? GetHandlerCard(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        return ability?.Handler
            .Match(
                onCard: c =>
                {
                    if (!ability.Location.HasFlag(Location.DigivolutionCard))
                    {
                        return c;
                    }

                    var character = gameCharacterRepository.GetCharacterFromCard(c);
                    return character?.TopCard ?? c;
                },
                onCharacter: gameCharacterRepository.GetTopCard,
                onPlayer: _ => null);
    }

    public Player GetHandlerPlayer(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId) ?? throw new InvalidOperationException("Could not find ability.");
        return GetHandlerPlayer(ability);
    }

    public GameCardId? GetOriginalSourceCard(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.OriginalSource;
    }

    public GameCardId? GetSourceCard(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?
            .Source
            .Match<GameCardId?>(
                c => c,
                onCharacter: i => null,
                p => null);
    }

    public (Player Player, IEnumerable<AbilityId> Abilities) GetTriggeredAbilitiesToActivate()
    {
        var (isTurnPlayer, abilities) = abilityStackRepository.GetTriggeredAbilitiesToActivate();
        var turnPlayer = gameStateRepository.GetTurnPlayer();
        return (
            Player: isTurnPlayer ? turnPlayer : Player.InvertPlayer(turnPlayer),
            Abilities: abilities);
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

    private bool ActivateAbility(RegisteredAbility ability, EventProperties? properties = null)
    {
        // Only activated, triggered, or immediate abilities can be activated.
        if (ability.AbilityType is not (AbilityType.Activated or AbilityType.Triggered or AbilityType.Immediate))
        {
            throw new ArgumentOutOfRangeException($"Ability type {ability.AbilityType} not supported.");
        }

        // Check the ability's handler is in its correct location.
        if (!AbilityHandlerIsInCorrectLocation(ability))
        {
            return false;
        }

        var (handlerGroup, globalGroup, count, resetEvent) = GetAbilityActivationCountInformation(ability);
        if ((globalGroup is not null &&
             abilityRepository.CheckGlobalActivationCount(globalGroup) >= count) ||
            (handlerGroup is not null &&
             abilityRepository.CheckHandlerActivationCount(handlerGroup) >= count))
        {
            return false;
        }

        // Check the activation condition has been fulfilled.
        if (!ability.Activation(
            ability.AbilityIdentifier,
            GetHandlerPlayer(ability),
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.TriggerEvent,
            properties?.ReasonAbility,
            properties is not null ? GetReasonPlayer(properties) : null))
        {
            return false;
        }

        // Update the activation details of the ability (e.g. count limit, and etc.).
        activatingEffects.AddLast(ability.AbilityIdentifier);
        if (globalGroup is not null)
        {
            abilityRepository.RegisterGlobalActivationCount(globalGroup, new(resetEvent, 0));
        }
        else if (handlerGroup is not null)
        {
            abilityRepository.RegisterHandlerActivationCount(handlerGroup, new(resetEvent, 0));
        }

        // If there is no operation to activate, then we simply return false.
        if (ability.Operation is null)
        {
            return false;
        }

        ability.Operation(
            ability.AbilityIdentifier,
            GetHandlerPlayer(ability),
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.ReasonAbility,
            properties is not null ? GetReasonPlayer(properties) : null);

        activatingEffects.Remove(ability.AbilityIdentifier);
        return true;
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
        return eventProperties.ReasonAbility.HasValue ? GetHandlerPlayer(eventProperties.ReasonAbility.Value) : eventProperties.ReasonPlayer;
    }
}