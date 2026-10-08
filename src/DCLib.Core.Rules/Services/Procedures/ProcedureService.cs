namespace DCLib.Core.Rules.Services.Procedures;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using AtomicActions;
using Models;
using QueryServices.Abilities;
using QueryServices.Field;
using Repositories.AbilityRepository;
using Repositories.GameStateRepository;
using StateServices;

/// <summary>
/// A service for setting up manual actions that can be performed against a Character (Digimon/Tamer) and a Card.
/// Often used for Digivolving, Linking, and Using an Option.
/// </summary>
internal sealed class ProcedureService : IProcedureService
{
    private readonly AtomicActionService atomicActionService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IQueryFieldService queryFieldService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public ProcedureService(
        AtomicActionService atomicActionService,
        IAbilityRepository abilityRepository,
        IGameStateRepository gameStateRepository,
        IQueryAbilityService queryAbilityService,
        IQueryFieldService queryFieldService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.atomicActionService = atomicActionService;
        this.abilityRepository = abilityRepository;
        this.gameStateRepository = gameStateRepository;
        this.queryAbilityService = queryAbilityService;
        this.queryFieldService = queryFieldService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public bool CanProcedureOnAny(GameCard card, TriggerEvent procedureType, Reason reasonModifier = Reason.None, RegisteredAbility? reasonAbility = null)
    {
        var eventProps = new EventProperties
        {
            TriggerEvent = TriggerEvent.None,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is not null ? queryAbilityService.GetHandlerPlayer(reasonAbility) : null,
            EventReason = Reason.None
        };
        return abilityRepository.GetProcedureAbilities()
            .Where(a => a.Handler == card.GlobalId)
            .Where(a => a.Event == procedureType)
            .Where(a => (Reason) a.ReasonModifier == reasonModifier)
            .Where(a => IsActive(a, eventProps))
            .Where(a =>
            {
                if (a.Target is null)
                {
                    return true;
                }
                
                var handlerPlayer = queryAbilityService.GetHandlerPlayer(a);
                return queryFieldService.IsExistingCharacter(
                    handlerPlayer,
                    a.TargetLocation.Owner,
                    a.TargetLocation.Opponent,
                    c => IsSatisfyTarget(a, c.CharacterIdentifier, reasonAbility?.AbilityIdentifier));
            })
            .Any(ability =>
            {
                if (ability.Value is null)
                {
                    return false;
                }

                var cost = ability.Value(ability.AbilityIdentifier, null, null, null, reasonAbility?.AbilityIdentifier);
                return gameStateRepository.CanPayCost(queryAbilityService.GetHandlerPlayer(ability), cost);
            });
    }
    
    public bool CanProcedureOnTarget(GameCard card, GameCharacter character, TriggerEvent procedureType, Reason reasonModifier = Reason.None, RegisteredAbility? reasonAbility = null)
    {
        var eventProps = new EventProperties
        {
            TriggerEvent = TriggerEvent.None,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is not null ? queryAbilityService.GetHandlerPlayer(reasonAbility) : null,
            EventReason = Reason.None
        };
        return abilityRepository.GetProcedureAbilities()
            .Where(a => a.Handler == card.GlobalId)
            .Where(a => a.Event == procedureType)
            .Where(a => (Reason) a.ReasonModifier == reasonModifier)
            .Where(a => IsActive(a, eventProps))
            .Where(a => IsSatisfyTarget(a, character.CharacterIdentifier))
            .Any(ability =>
            {
                if (ability.Value is null)
                {
                    return false;
                }

                var cost = ability.Value(ability.AbilityIdentifier, null, null, null, null);
                return gameStateRepository.CanPayCost(queryAbilityService.GetHandlerPlayer(ability), cost);
            });
    }

    public bool CanPayMemoryCost(RegisteredAbility ability)
    {
        if (ability.AbilityType is not AbilityType.Procedure || ability.Value is null)
        {
            return false;
        }

        var memoryCost = ability.Value(ability.AbilityIdentifier, null, null, null, null);
        
        // TODO: Check immediate abilities for memory cost reduction.
        return gameStateRepository.CanPayCost(queryAbilityService.GetHandlerPlayer(ability), memoryCost);
    }
    
    public IEnumerable<ProcedureCardAction> GetAvailableProcedures(Player player)
    {
        return abilityRepository.GetProcedureAbilities()
            // Get only procedures for a specific player.
            .Where(ability => queryAbilityService.GetHandlerPlayer(ability) == player)
            // The Location check only matters for Main Phase actions, so we filter here.
            .Where(queryAbilityService.IsHandlerInLocation)
            // Check that the ability is active.
            .Where(ability => IsActive(ability))
            // Check that the memory for the procedure can be paid.
            .Where(CanPayMemoryCost)
            // Get a list of targets and create Procedure actions for them.
            .SelectMany(GetProcedureActionsFromTarget);
    }

    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        // If the ability is not a procedure-type ability, or is not registered to a card. It is not considered active.
        if (ability.AbilityType is not AbilityType.Procedure || !ability.Handler.IsCard)
        {
            return false;
        }
        
        var isSatisfyCondition = queryAbilityService.IsSatisfyCondition(ability, eventProperties);
        return isSatisfyCondition;
    }

    public void PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true, RegisteredAbility? reasonAbility = null)
    {
        if (ability.Operation is null || ability.Value is null
            || (ability.Target is not null && !ability.Target(ability.AbilityIdentifier, null, targetCharacter, null, reasonAbility?.AbilityIdentifier)))
        {
            return;
        }
        
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        GameCharacterId[] targetCharacters = targetCharacter.HasValue ? [targetCharacter.Value] : [];
        
        // TODO: Perform interruptive effects for the trigger event.
        
        // Pay the memory cost.
        if (payCost)
        {
            if (false)
            {
                // If the memory cost cannot be paid, do not perform the procedure.
                return;
            }

            var cost = ability.Value(ability.AbilityIdentifier, null, null, null, reasonAbility?.AbilityIdentifier);
            if (gameStateRepository.CanPayCost(handlerPlayer, cost))
            {
                atomicActionService.PayCost(handlerPlayer, cost);
            }
        }
        
        var result = ability.Operation(ability.AbilityIdentifier, handlerPlayer, [], targetCharacters, handlerPlayer, reasonAbility?.AbilityIdentifier, null);
        if (result > 0)
        {
            // If the result is positive, the procedure is considered successful meaning we trigger the event(s).
            var eventReason = (Reason) ability.ReasonModifier;
            if (reasonAbility is not null && !reasonAbility.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Rule))
            {
                eventReason |= Reason.Effect;
            }
            
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = ability.Event,
                TargetCards = [ability.Handler.AsCard],
                TargetCharacters = targetCharacters,
                TargetPlayer = handlerPlayer,
                EventReason = eventReason,
                ReasonPlayer = reasonAbility is not null ? queryAbilityService.GetHandlerPlayer(reasonAbility) : handlerPlayer,
                ReasonAbility = reasonAbility?.AbilityIdentifier,
            });
        }
    }

    private IEnumerable<ProcedureCardAction> GetProcedureActionsFromTarget(RegisteredAbility ability)
    {
        if (ability.Target is null)
        {
            return [new ProcedureCardAction(ability.AbilityIdentifier, null)];
        }
        
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        return queryFieldService.GetMatchingCharacters(
            handlerPlayer,
            ability.TargetLocation.Owner,
            ability.TargetLocation.Opponent,
            c => IsSatisfyTarget(ability, c.CharacterIdentifier))
            .Select(c => new ProcedureCardAction(ability.AbilityIdentifier, c.CharacterIdentifier));
    }

    private bool IsSatisfyTarget(RegisteredAbility ability, GameCharacterId? targetCharacter, AbilityId? reasonAbility = null)
    {
        if (ability.Target is null)
        {
            return true;
        }
        
        return ability.Target(ability.AbilityIdentifier, null, targetCharacter, null, reasonAbility);
    }
}