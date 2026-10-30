namespace DCLib.Core.Rules.GameplayServices.Attack;

using AbilityActivationService.Activate;
using AbilityStateServices.QuickAbility;
using Abstractions.Exceptions;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Character;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;

/// <summary>
/// Provides the functionality to check what attacks are legal and begin attacks.
/// </summary>
internal sealed class AttackService
{
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IQuickAbilityService quickAbilityService;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly ICharacterActionService characterActionService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly IQueryCardService queryCardService;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly MoveZoneService moveZoneService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly IQueryFieldService queryFieldService;
    private readonly IResetService resetService;

    public AttackService(
        IAppliedEffectService appliedEffectService,
        IQuickAbilityService quickAbilityService,
        IAbilityActivateService abilityActivateService,
        ICharacterActionService characterActionService,
        IQueryCharacterService queryCharacterService,
        IQueryCardService queryCardService,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        IQueryFieldService queryFieldService,
        MoveZoneService moveZoneService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        IResetService resetService)
    {
        this.appliedEffectService = appliedEffectService;
        this.quickAbilityService = quickAbilityService;
        this.abilityActivateService = abilityActivateService;
        this.characterActionService = characterActionService;
        this.queryCharacterService = queryCharacterService;
        this.queryCardService = queryCardService;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.moveZoneService = moveZoneService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.queryFieldService = queryFieldService;
        this.resetService = resetService;
    }

    public Task ActivateCounterEffect(Player defendingPlayer, GameCharacter? attacker,  Player attackingPlayer, CancellationToken cancellationToken = default)
    {
        var counterProps = new EventProperties
        {
            TriggerEvent = TriggerEvent.Counter,
            TargetCharacters = attacker is not null ? [attacker.CharacterIdentifier] : [],
            TargetPlayer = defendingPlayer,
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Rule,
        };
        
        // Activate [Counter] abilities directly, only 1 [Counter] can be used per attack.
        var counterAbilities = quickAbilityService.GetCounterAbilities(defendingPlayer, counterProps);
        if (!counterAbilities.Any())
        {
            return Task.CompletedTask;
        }
        
        return abilityActivateService.ActivateSingleAbilityFromOptions(defendingPlayer, counterAbilities, counterProps, true, cancellationToken);
    }
    
    public void BlockWithTarget(GameCharacter blocker)
    {
        gameStateRepository.SetAttackTarget(blocker.CharacterIdentifier);
        
        var blockingPlayer = gameFieldRepository.GetCharacterController(blocker.CharacterIdentifier)
            ?? throw new InvalidGameStateException("Could not find controller of the blocking character.");
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Block,
            TargetCharacters = [blocker.CharacterIdentifier],
            TargetPlayer = Player.InvertPlayer(blockingPlayer),
            ReasonPlayer = blockingPlayer,
            EventReason = Reason.Rule
        });
    }

    public bool DeclareAttackOnCharacter(GameCharacter attacker, GameCharacter attackTarget)
    {
        if (!IsAbleToAttackTarget(attacker, attackTarget, true) || !PayAttackCost(attacker))
        {
            return false;
        }

        var attackingPlayer = gameFieldRepository.GetCharacterController(attacker.CharacterIdentifier) 
            ?? throw new InvalidGameStateException("Could not find controller for character.");
        var defendingPlayer = gameFieldRepository.GetCharacterController(attackTarget.CharacterIdentifier) 
            ?? throw new InvalidGameStateException("Could not find controller for character.");
        if (!gameStateRepository.StartAttack(attacker.CharacterIdentifier, attackingPlayer, attackTarget.CharacterIdentifier, defendingPlayer))
        {
            return false;
        }

        AddAttackTriggers(attacker, null);
        return true;
    }

    public bool DeclareAttackOnPlayer(GameCharacter attacker, Player targetPlayer)
    {
        if (!IsAbleToAttackPlayer(attacker, true) || !PayAttackCost(attacker))
        {
            return false;
        }

        var attackingPlayer = gameFieldRepository.GetCharacterController(attacker.CharacterIdentifier)
            ?? throw new InvalidGameStateException("Could not find controller for character.");
        if (!gameStateRepository.StartAttack(attacker.CharacterIdentifier, attackingPlayer, targetPlayer))
        {
            return false;
        }

        AddAttackTriggers(attacker, targetPlayer);
        return true;
    }

    public IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackOptions(Player turnPlayer)
    {
        var validAttackers = gameFieldRepository.GetCharactersInBattleArea(turnPlayer)
            .Select(queryCharacterService.GetCharacter)
            .Where(character => queryCharacterService.IsAbleToAttack(character));

        return validAttackers.SelectMany(GetAttackTargets);

        IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackTargets(GameCharacter attacker)
        {
            var opponent = Player.InvertPlayer(turnPlayer);
            var characterTargets = gameFieldRepository.GetCharactersInBattleArea(opponent)
                .Select(queryCharacterService.GetCharacter)
                .Where(target => IsAbleToAttackTarget(attacker, target))
                .Select(target => (attacker.CharacterIdentifier, (GameCharacterId?)target.CharacterIdentifier));

            return IsAbleToAttackPlayer(attacker)
                ? [(attacker.CharacterIdentifier, null), ..characterTargets]
                : characterTargets;
        }
    }

    public GameCard? GetAttackSecurityCard()
    {
        return gameStateRepository.GetAttackState()?.CurrentSecurityCheck is { } securityCard
            ? queryCardService.GetCardById(securityCard)
            : null;
    }
    
    public int? GetAttackSecurityCheckCount()
    {
        return gameStateRepository.GetAttackState()?.SecurityCheckCount;
    }

    public (GameCharacterId? Attacker, GameCharacterId? Target, Player? TargetPlayer, int SecurityCheckCount, Player AttackingPlayer, Player DefendingPlayer) GetAttackState()
    {
        return gameStateRepository.GetAttackState() is { } attackState
            ? (attackState.Attacker, attackState.Target, attackState.TargetPlayer, attackState.SecurityCheckCount, attackState.AttackingPlayer, attackState.DefendingPlayer)
            : throw new InvalidGameStateException("Attack state is not set up.");
    }

    public AttackStep? GetAttackStep()
    {
        return gameStateRepository.GetAttackState()?.Step;
    }

    public IEnumerable<GameCharacterId> GetBlockerOptions(Player targetPlayer)
    {
        var validBlockers = gameFieldRepository.GetCharactersInBattleArea(targetPlayer)
            .Select(queryCharacterService.GetCharacter)
            .Where(queryCharacterService.IsCanBlock);

        return validBlockers.Select(blocker => blocker.CharacterIdentifier);
    }

    public void RemoveSecurityCard(GameCard card, Player attackingPlayer)
    {
        gameStateRepository.SetAttackSecurityCheck(card);
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.SecurityRemoved,
            TargetCards = [card.GlobalId],
            TargetPlayer = gameFieldRepository.GetCardController(card.GlobalId),
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Battle
        });
    }

    public async Task<bool> PerformBattle(GameCharacter attacker, GameCharacter attackTarget, CancellationToken cancellationToken = default)
    {
        // TODO: Allow comparing of other values, such as Digivolution Sources if any Digimon has Iceclad.
        // TODO: Create a GetDP method inside the CharacterQueryService.
        GameCharacter? battleWinner = null;
        var attackerPower = GetCharacterPower(attacker);
        var targetPower = GetCharacterPower(attackTarget);
        if (attackerPower < targetPower)
        {
            await moveZoneService.DeleteCharacters([attacker], Reason.Battle, cancellationToken);
            battleWinner = attackTarget;
        } 
        else if (targetPower < attackerPower)
        {
            await moveZoneService.DeleteCharacters([attackTarget], Reason.Battle, cancellationToken);
            battleWinner = attacker;
        }
        else
        {
            await moveZoneService.DeleteCharacters([attacker, attackTarget], Reason.Battle, cancellationToken);
        }
        
        if (battleWinner is not null)
        {
            // Trigger a battle has been won effects.
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = TriggerEvent.WinBattle,
                TargetCharacters = [ battleWinner.CharacterIdentifier ],
                EventReason = Reason.Battle | Reason.Rule,
            });
        }
        
        // Trigger end of battle effects.
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster( new EventProperties
        {
            TriggerEvent = TriggerEvent.EndOfBattle,
            TargetCharacters = [attacker.CharacterIdentifier, attackTarget.CharacterIdentifier],
            EventReason = Reason.Battle,
        });
        
        resetService.ResetAllForEvent(ResetEvent.BattleEnd);
        return true;
    }

    public async Task<bool> PerformSecurityBattle(GameCharacter attacker, GameCard topSecurityCard, CancellationToken cancellationToken = default)
    {
        var attackerPower = GetCharacterPower(attacker);
        var targetPower = GetSecurityPower(topSecurityCard);
        if (attackerPower < targetPower)
        {
            await moveZoneService.DeleteCharacters([attacker], Reason.Battle, cancellationToken);
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = TriggerEvent.WinBattle,
                TargetCards = [topSecurityCard.GlobalId],
                EventReason = Reason.Battle
            });
        } 
        else if (targetPower < attackerPower)
        {
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = TriggerEvent.WinBattle,
                TargetCharacters = [attacker.CharacterIdentifier],
                EventReason = Reason.Battle
            });
        }
        else
        {
            await moveZoneService.DeleteCharacters([attacker], Reason.Battle, cancellationToken);
        }
        
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.EndOfBattle,
            TargetCharacters = [attacker.CharacterIdentifier],
            EventReason = Reason.Battle
        });
        
        resetService.ResetAllForEvent(ResetEvent.BattleEnd);
        return true;
    }

    public async Task<GameCard?> PerformSecurityCheck(Player attackingPlayer, Player defendingPlayer, CancellationToken cancellationToken = default)
    {
        var securityCards = gameFieldRepository.GetCardsInSecurity(defendingPlayer);
        if (!securityCards.Any())
        {
            return null;
        }
        
        var topSecurityCard = queryCardService.GetCardById(securityCards.First());
        RemoveSecurityCard(topSecurityCard, attackingPlayer);
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.SecurityRemoved,
            TargetCards = [topSecurityCard.GlobalId],
            TargetPlayer = defendingPlayer,
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Rule,
        });
        
        // Abilities triggered by the activated security effect take priority over the effects triggered by removing a security.
        // So we add the effects triggered by the security removal first to the stack. Effects triggered by the [Security] effect
        // will be added after this call.
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                
        // Forcefully activate all [Security] effects, player chooses order.
        var securityProps = new EventProperties
        {
            TriggerEvent = TriggerEvent.SecurityRemoved,
            ReasonPlayer = attackingPlayer,
            TargetCards = [topSecurityCard.GlobalId],
            TargetPlayer = defendingPlayer,
            EventReason = Reason.Rule,
        };
        var securityAbilities = quickAbilityService.GetSecurityAbilitiesForCard(topSecurityCard.GlobalId, securityProps);
        if (securityAbilities.Any())
        {
            // Force the activation of all [Security] effects.
            await abilityActivateService.ActivateAbilities(defendingPlayer, securityAbilities, securityProps, cancellationToken);
        }

        return topSecurityCard;
    }

    private int GetCharacterPower(GameCharacter character)
    {
        return queryCharacterService.GetDp(character);
    }

    private int GetSecurityPower(GameCard securityCard)
    {
        // TODO: Change this to be impacted by applied effects that increase or decrease Security Digimon's DP.
        return securityCard.CardData.DP; 
    }

    public bool IsAbleToAttackPlayer(GameCharacter attacker, bool checkAttackCost = false) =>
        queryCharacterService.IsAbleToAttack(attacker, checkAttackCost);

    public bool IsAbleToAttackTarget(GameCharacter attacker, GameCharacter target, bool checkAttackCost = true) =>
        queryCharacterService.IsAbleToAttack(attacker, checkAttackCost)
        && queryCharacterService.IsDigimon(target)
        && target.Suspended is Position.Suspended;

    private bool PayAttackCost(GameCharacter character) =>
        queryCharacterService.IsAbleToPayAttackCost(character) && characterActionService.Suspend(character);

    private void AddAttackTriggers(
        GameCharacter attacker,
        Player? targetPlayer)
    {
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.AttackDeclaration,
            EventReason = Reason.Rule, // TODO: Add effect if we can determine that an effect declared the attack, this does not equate to the rest of the attack process.
            ReasonAbility = null, // TODO: Grab the currently activating ability to set as the reason ability.
            ReasonPlayer = gameFieldRepository.GetCharacterController(attacker.CharacterIdentifier),
            TargetCharacters = [attacker.CharacterIdentifier],
            TargetCards = [],
            TargetPlayer = targetPlayer,
        });
    }

    public void ProceedToCounterStep(Player attackingPlayer)
    {
        gameStateRepository.AdvanceToAttackStep(AttackStep.Counter);
        var attacker = gameStateRepository.GetAttackState()?.Attacker;
        GameCharacterId[] targetCharacters = attacker is not null
            ? [attacker.Value]
            : [];
        
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Counter,
            TargetCharacters = targetCharacters,
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.None
        });
    }

    public void ProceedToBlockerStep() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Blocker);

    public void ProceedToPiercingCheck() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.PiercingCheck);

    public void ProceedToSecurityBattle() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.SecurityBattle);

    public void ProceedByResolvingAttackTarget(GameCharacterId? attacker, Player attackingPlayer)
    {
        // Check that there is a character attack target character selected, if there is move to the Battle Step.
        // If there is not, check that the attack target player has security, if there is move to Security.
        // If there is not, move to Player which declares the attacking player has won the game.
        var attackState = gameStateRepository.GetAttackState();
        if (attackState?.Target is not null)
        {
            // Proceed to performing battle between attacker and target.
            gameStateRepository.AdvanceToAttackStep(AttackStep.Battle);
        }
        else if (attackState?.TargetPlayer is not null)
        {
            // If there is no security, 
            // Proceed to registering the victory condition.
            // Proceed to performing securities.
            var nextAttackStep = HasSecurity(attackState.TargetPlayer.Value)
                ? AttackStep.RevealSecurity
                : AttackStep.Player;
            gameStateRepository.AdvanceToAttackStep(nextAttackStep);
        }
        else
        {
            // The attack has no targets at all, we should simply end the attack.
            ProceedToEndOfAttack(attacker, attackingPlayer);
        }
    }

    public void ProceedByResolvingPiercing(GameCharacterId? attackingCharacter, Player attackingPlayer)
    {
        if (false)
        {
            // If piercing for this attack has been enabled, proceed to revealing security.
            gameStateRepository.AdvanceToAttackStep(AttackStep.RevealSecurity);
            return;
        }
        
        // End the attack if there is no piercing.
        ProceedToEndOfAttack(attackingCharacter, attackingPlayer);
    }

    public void ProceedByCheckingSecurityAttack(GameCharacter? attacker, Player attackingPlayer, Player defendingPlayer)
    {
        var securityAttack = attacker is not null ? queryCharacterService.GetSecurityAttack(attacker) : 0;
        var securityCheckCount = gameStateRepository.GetAttackState()?.SecurityCheckCount
            ?? throw new InvalidGameStateException("Attack state is not set up.");

        if (securityAttack < securityCheckCount && HasSecurity(defendingPlayer))
        {
            // Return back to revealing a new security.
            gameStateRepository.AdvanceToAttackStep(AttackStep.RevealSecurity);
            return;
        }
                
        ProceedToEndOfAttack(attacker?.CharacterIdentifier, attackingPlayer);
    }

    public void ProceedToSecurityConcluded() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.SecurityChecksFinished);

    public void ProceedToEndOfAttack(GameCharacterId? attackingCharacter, Player attackingPlayer)
    {
        gameStateRepository.AdvanceToAttackStep(AttackStep.EndOfAttack);
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.EndOfAttack,
            TargetCharacters = attackingCharacter is not null ? [attackingCharacter.Value] : [],
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Rule,
        });
    }

    public void ProceedToAttackCleanup() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.AttackCleanup);

    public bool FinishAttack()
    {
        return gameStateRepository.FinishAttack();
    }

    private bool HasSecurity(Player defendingPlayer)
    {
        return queryFieldService.IsExistingCards(defendingPlayer, Location.Security, Location.Unknown);
    }
}
