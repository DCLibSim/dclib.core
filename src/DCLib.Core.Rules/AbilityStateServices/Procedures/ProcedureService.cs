namespace DCLib.Core.Rules.AbilityStateServices.Procedures;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Immediate;

/// <summary>
/// A service for setting up manual actions that can be performed against a Character (Digimon/Tamer) and a Card.
/// Often used for Digivolving, Linking, and Using an Option.
/// </summary>
internal sealed class ProcedureService : IProcedureService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IImmediateAbilityService immediateAbilityService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IQueryFieldService queryFieldService;

    public ProcedureService(
        IAbilityRepository abilityRepository,
        IGameStateRepository gameStateRepository,
        IImmediateAbilityService immediateAbilityService,
        IQueryAbilityService queryAbilityService,
        IQueryFieldService queryFieldService)
    {
        this.abilityRepository = abilityRepository;
        this.gameStateRepository = gameStateRepository;
        this.immediateAbilityService = immediateAbilityService;
        this.queryAbilityService = queryAbilityService;
        this.queryFieldService = queryFieldService;
    }

    public bool CanPayMemoryCost(RegisteredAbility registeredAbility)
    {
        return IsSatisfyCost(registeredAbility);
    }

    public bool CanProcedureOnAny(
        Player executingPlayer,
        GameCard card,
        TriggerEvent procedureType,
        Reason procedureSubType,
        RegisteredAbility? reasonAbility = null,
        int? overrideCost = null)
    {
        var eventProps = new EventProperties
        {
            TriggerEvents = [TriggerEvent.None],
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is not null ? queryAbilityService.GetHandlerPlayer(reasonAbility) : null,
            EventReason = Reason.None
        };
        return GetProcedureFromHandler(card.GlobalId, procedureType, procedureSubType, executingPlayer)
            .Where(a => IsActive(a, eventProps))
            .Where(a =>
            {
                if (a.Target is null)
                {
                    return true;
                }
                
                // TODO: We should check whether we also need to do this for target cards as well.
                var handlerPlayer = queryAbilityService.GetHandlerPlayer(a);
                return queryFieldService.IsExistingCharacter(
                    handlerPlayer,
                    a.TargetLocation.Owner,
                    a.TargetLocation.Opponent,
                    c => IsSatisfyTarget(a, null, c.CharacterIdentifier));
            })
            .Any(a => IsSatisfyCost(a, overrideCost));
    }

    public bool CanProcedureOnExistingTargets(GameCardId handler, EventProperties eventProperties, bool skipRequirements, int? overrideCost = null)
    {
        return GetProceduresOnExistingTargets(handler, eventProperties.EventReason, eventProperties, skipRequirements, overrideCost)
            .Any();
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
            .SelectMany(GetActionsFromProcedure);
    }

    public IEnumerable<RegisteredAbility> GetProceduresOnExistingTargets(
        GameCardId handler,
        Reason procedureSubtype,
        EventProperties eventProperties,
        bool skipRequirements,
        int? overrideCost = null)
    {
        return eventProperties.TriggerEvents
            .SelectMany(procedureType => GetProcedureFromHandler(handler, procedureType, procedureSubtype, eventProperties.TargetPlayer))
            .Distinct()
            // Check that the procedure fulfills its conditions, generally the Condition shouldn't be checking against Event Properties.
            // Since it needs to be checking for an open game state that never has them.
            // 
            .Where(ability => IsActive(ability, eventProperties))
            // As the condition doesn't check the event properties, run a re-check on the activation condition.
            // In case there are any reason ability-specific checks we need to verify against the target.
            .Where(ability => skipRequirements || IsSatisfyActivationCondition(ability, eventProperties))
            // Check that the cost for a procedure can be paid.
            .Where(ability => IsSatisfyCost(ability, overrideCost))
            // Verify existing targets are satisfied. If the condition is skipped, we ignore the target check.
            .Where(ability => skipRequirements || SatisfyAllTargets(ability));
        
        bool SatisfyAllTargets(RegisteredAbility ability)
        {
            // We need to make sure an ability can be executed on all targets of a procedure.
            // If there are no targets currently pre-selected, we can ignore this check for now.
            // As the plan is to select targets later on in the future.
            var hasTargetCards = eventProperties.TargetCards.Any();
            var hasTargetCharacters = eventProperties.TargetCharacters.Any();
            if (ability.Target is null || (!hasTargetCards && !hasTargetCharacters))
            {
                return true;
            }

            // Check that all cards and character targets are valid for the procedure operation.
            return (!hasTargetCards || eventProperties.TargetCards.All(c =>
                       ability.Target(ability.AbilityIdentifier, c, null, null, null)))
                   && (!hasTargetCharacters || eventProperties.TargetCharacters.All(c =>
                       ability.Target(ability.AbilityIdentifier, null, c, null, null)));
        }
    }

    private IEnumerable<RegisteredAbility> GetProcedureFromHandler(GameCardId handler, TriggerEvent procedureType, Reason procedureSubtype, Player? player)
    {
        return queryAbilityService.GetAbilitiesRegisteredToHandler(handler, AbilityType.Procedure)
            // Get only procedures for the particular procedure type(s) defined by event and modifier.
            // The Procedure Sub-type should always be an exact match, and never a bitwise match.
            .Where(ability => ability.Event == procedureType && (ability.ReasonModifier == (ulong) procedureSubtype))
            // Make sure that the procedures are registered to be allowed for the performing player.
            // This may be irrelevant, and we might be able to remove this depending on future rules.
            .Where(ability => !player.HasValue || queryAbilityService.GetHandlerPlayer(ability) == player);
    }

    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        // If the ability is not a procedure-type ability, or is not registered to a card. It is not considered active.
        if (ability.AbilityType is not AbilityType.Procedure || !ability.Handler.IsCard)
        {
            return false;
        }
        
        // For procedure services we do not check whether the card is in the correct location.
        // This is because the location only determines where it can be executed from manually in an open game state.
        // An effect can execute a procedure from anywhere on the field.
        var isSatisfyCondition = queryAbilityService.IsSatisfyCondition(ability, eventProperties);
        return isSatisfyCondition;
    }
    
    public bool IsSatisfyActivationCondition(RegisteredAbility ability, EventProperties? properties)
    {
        // The activation condition is not checked or used during a manual game action check.
        // This check is only ever executed upon being told to perform a procedure from an activating ability.
        if (ability.Activation is null)
        {
            // No activation is defined, so it always returns as true.
            return true;
        }

        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        return ability.Activation(
            ability.AbilityIdentifier,
            handlerPlayer,
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.ReasonAbility,
            properties is not null ? queryAbilityService.GetReasonPlayer(properties) : null);
    }
    
    public bool IsSatisfyCost(RegisteredAbility ability, int? overrideCost = null)
    {
        // All procedures should have a value either as a function or integer, if it's not got one it's invalid so don't allow it through.
        if (ability.Value is null)
        {
            return false;
        }

        // If we aren't calculating the memory cost for this procedure, skip this check.
        if (overrideCost.HasValue)
        {
            // Check that the new cost can be paid instead.
            return gameStateRepository.CanPayCost(queryAbilityService.GetHandlerPlayer(ability), overrideCost.Value);
        }

        // TODO: Check immediate abilities for changes in memory cost.
        
        var cost = ability.Value(ability.AbilityIdentifier, ability.Handler.AsCard, null, null, null, Reason.None);
        return gameStateRepository.CanPayCost(queryAbilityService.GetHandlerPlayer(ability), cost);
    }

    public bool IsValidTarget(GameCardId handler, TriggerEvent procedureType, Reason procedureSubtype, GameCardId? targetCard, GameCharacterId? targetCharacter)
    {
        // This method purely checks only the target condition, this is used for a re-check of a condition (such as Link rules check), it can also be
        // called by the scripting engine for checking if only the target is satisfied.
        
        // Because of this we should skip the cost check, the location check, target location check, and condition check.
        var procedures = GetProcedureFromHandler(handler, procedureType, procedureSubtype, null);
        return procedures.Any(ability => IsSatisfyTarget(ability, targetCard, targetCharacter));
    }

    private IEnumerable<ProcedureCardAction> GetActionsFromProcedure(RegisteredAbility ability)
    {
        if (ability.Target is null)
        {
            return [new ProcedureCardAction(ability.AbilityIdentifier, null)];
        }
        
        // Determine whether we should also allow target cards, 
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        return queryFieldService.GetMatchingCharacters(
            handlerPlayer,
            ability.TargetLocation.Owner,
            ability.TargetLocation.Opponent,
            c => IsSatisfyTarget(ability, null, c.CharacterIdentifier))
            .Select(c => new ProcedureCardAction(ability.AbilityIdentifier, c.CharacterIdentifier));
    }

    private bool IsSatisfyTarget(RegisteredAbility ability, GameCardId? targetCard, GameCharacterId? targetCharacter)
    {
        if (ability.Target is null)
        {
            return true;
        }
        
        return ability.Target(ability.AbilityIdentifier, targetCard, targetCharacter, null, null);
    }
}