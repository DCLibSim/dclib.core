namespace DCLib.Core.Rules.AbilityStateServices.Procedures;

using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;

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

    public bool CanPayMemoryCost(RegisteredAbility registeredAbility)
    {
        return IsSatisfyCost(registeredAbility);
    }

    public bool CanProcedureOnAny(GameCard card, TriggerEvent procedureType, Reason reasonModifier = Reason.None, RegisteredAbility? reasonAbility = null,
        bool calculateCost = true)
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
            .Any(a => IsSatisfyCost(a, calculateCost));
    }

    public bool CanProcedureOnTarget(GameCard card, GameCharacter character, TriggerEvent procedureType, Reason reasonModifier = Reason.None,
        RegisteredAbility? reasonAbility = null, bool calculateCost = true)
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
            .Any(a => IsSatisfyCost(a, calculateCost));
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
            .Where(a => IsSatisfyCost(a))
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

    public bool IsValidLinkTarget(GameCard gameCard, GameCharacter gameCharacter)
    {
        return CanProcedureOnTarget(gameCard, gameCharacter, TriggerEvent.Linked, Reason.None, null, false);
    }

    public void PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true)
    {
        if (ability.Operation is null || ability.Value is null
            || (ability.Target is not null && !ability.Target(ability.AbilityIdentifier, null, targetCharacter, null, null)))
        {
            return;
        }
        
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        GameCharacterId[] targetCharacters = targetCharacter.HasValue ? [targetCharacter.Value] : [];
        
        // TODO: Perform interruptive effects for the trigger event.
        
        // Pay the memory cost.
        if (payCost)
        {
            var cost = ability.Value(ability.AbilityIdentifier, null, null, null, null);
            if (gameStateRepository.CanPayCost(handlerPlayer, cost))
            {
                atomicActionService.PayCost(handlerPlayer, cost);
            }
        }
        
        var result = ability.Operation(ability.AbilityIdentifier, handlerPlayer, [], targetCharacters, handlerPlayer, null, null);
        if (result > 0)
        {
            // If the result is positive, the procedure is considered successful meaning we trigger the event(s).
            var eventReason = (Reason) ability.ReasonModifier;
            
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = ability.Event,
                TargetCards = [ability.Handler.AsCard],
                TargetCharacters = targetCharacters,
                TargetPlayer = handlerPlayer,
                EventReason = eventReason,
                ReasonPlayer = handlerPlayer,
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

    private bool IsSatisfyCost(RegisteredAbility ability, bool calculateCost = true)
    {
        // All procedures should have a value either as a function or integer, if it's not got one it's invalid so don't allow it through.
        if (ability.Value is null)
        {
            return false;
        }

        // If we aren't calculating the memory cost for this procedure, skip this check.
        if (!calculateCost)
        {
            return true;
        }

        // TODO: Check immediate abilities for changes in memory cost.
        
        var cost = ability.Value(ability.AbilityIdentifier, null, null, null, null);
        return gameStateRepository.CanPayCost(queryAbilityService.GetHandlerPlayer(ability), cost);
    }
}