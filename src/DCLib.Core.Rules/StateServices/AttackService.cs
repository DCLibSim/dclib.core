namespace DCLib.Core.Rules.StateServices;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Abstractions.Services.GameStateService.Types;
using AtomicActions;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Services;

/// <summary>
/// Provides the functionality to check what attacks are legal and begin attacks.
/// </summary>
internal sealed class AttackService
{
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IAbilityService abilityService;
    private readonly AtomicActionService atomicActionService;
    private readonly CharacterQueryService characterQueryService;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly MoveZoneService moveZoneService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public AttackService(
        IAppliedEffectService appliedEffectService,
        IAbilityService abilityService,
        AtomicActionService atomicActionService,
        CharacterQueryService characterQueryService,
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        MoveZoneService moveZoneService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.appliedEffectService = appliedEffectService;
        this.abilityService = abilityService;
        this.atomicActionService = atomicActionService;
        this.characterQueryService = characterQueryService;
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.moveZoneService = moveZoneService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public void BlockWithTarget(GameCharacter blocker)
    {
        gameStateRepository.SetAttackTarget(blocker.CharacterIdentifier);
        
        var blockingPlayer = gameFieldRepository.GetCharacterController(blocker.CharacterIdentifier)
            ?? throw new InvalidOperationException("Could not find controller of the blocking character.");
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
            ?? throw new InvalidOperationException("Could not find controller for character.");
        var defendingPlayer = gameFieldRepository.GetCharacterController(attackTarget.CharacterIdentifier) 
            ?? throw new InvalidOperationException("Could not find controller for character.");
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
            ?? throw new InvalidOperationException("Could not find controller for character.");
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
            .Select(characterQueryService.GetCharacter)
            .Where(character => IsAbleToAttack(character));

        return validAttackers.SelectMany(GetAttackTargets);

        IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackTargets(GameCharacter attacker)
        {
            var opponent = Player.InvertPlayer(turnPlayer);
            var characterTargets = gameFieldRepository.GetCharactersInBattleArea(opponent)
                .Select(characterQueryService.GetCharacter)
                .Where(target => IsAbleToAttackTarget(attacker, target))
                .Select(target => (attacker.CharacterIdentifier, (GameCharacterId?)target.CharacterIdentifier));

            return IsAbleToAttackPlayer(attacker)
                ? [(attacker.CharacterIdentifier, null), ..characterTargets]
                : characterTargets;
        }
    }

    public IEnumerable<GameCharacterId> GetBlockerOptions(Player targetPlayer)
    {
        var validBlockers = gameFieldRepository.GetCharactersInBattleArea(targetPlayer)
            .Select(characterQueryService.GetCharacter)
            .Where(characterQueryService.IsCanBlock);

        return validBlockers.Select(blocker => blocker.CharacterIdentifier);
    }

    // TODO: Set up as query field service.
    public bool HasSecurity(Player player) =>
        gameFieldRepository.GetCardsInSecurity(player).Any();

    public void RemoveSecurityCard(GameCard card, Player attackingPlayer)
    {
        gameStateRepository.SetAttackSecurityCheck(card);
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.SecurityRemoved,
            TargetCards = [card.FieldId],
            TargetPlayer = gameFieldRepository.GetCardController(card.FieldId),
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Battle
        });
    }

    public bool PerformBattle(GameCharacter attacker, GameCharacter attackTarget)
    {
        // TODO: Allow comparing of other values, such as Digivolution Sources if any Digimon has Iceclad.
        // TODO: Create a GetDP method inside the CharacterQueryService.
        GameCharacter? battleWinner = null;
        var attackerPower = GetCharacterPower(attacker);
        var targetPower = GetCharacterPower(attackTarget);
        if (attackerPower < targetPower)
        {
            moveZoneService.DeleteCharacters([attacker], Reason.Battle);
            battleWinner = attackTarget;
        } 
        else if (targetPower < attackerPower)
        {
            moveZoneService.DeleteCharacters([attackTarget], Reason.Battle);
            battleWinner = attacker;
        }
        else
        {
            moveZoneService.DeleteCharacters([attacker, attackTarget], Reason.Battle);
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

        return true;
    }

    public bool PerformSecurityBattle(GameCharacter attacker, GameCard topSecurityCard)
    {
        var attackerPower = GetCharacterPower(attacker);
        var targetPower = GetSecurityPower(topSecurityCard);
        if (attackerPower < targetPower)
        {
            moveZoneService.DeleteCharacters([attacker], Reason.Battle);
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = TriggerEvent.WinBattle,
                TargetCards = [topSecurityCard.FieldId],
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
            moveZoneService.DeleteCharacters([attacker], Reason.Battle);
        }
        
        return true;
    }

    private int GetCharacterPower(GameCharacter character)
    {
        // TODO: Change this to get DP directly from the Character, rather than the Card. The DP can be impacted by applied effects as well.
        var card = gameCardRepository.Get(character.TopCard)
            ?? throw new InvalidOperationException($"Top card {character.TopCard} was not found.");
        return card.CardData.DP;
    }

    private int GetSecurityPower(GameCard securityCard)
    {
        // TODO: Change this to be impacted by applied effects that increase or decrease Security Digimon's DP.
        return securityCard.CardData.DP; 
    }

    // TODO: Move IsAbleToAttack specifically to CharacterQueryService.
    public bool IsAbleToAttack(GameCharacter character, bool checkAttackCost = true) =>
        gameFieldRepository.GetCharacterController(character.CharacterIdentifier) == gameStateRepository.GetTurnPlayer()
        && characterQueryService.IsDigimon(character)
        && (!checkAttackCost || IsAbleToPayAttackCost(character));

    public bool IsAbleToAttackPlayer(GameCharacter attacker, bool checkAttackCost = false) =>
        IsAbleToAttack(attacker, checkAttackCost);

    public bool IsAbleToAttackTarget(GameCharacter attacker, GameCharacter target, bool checkAttackCost = true) =>
        IsAbleToAttack(attacker, checkAttackCost)
        && characterQueryService.IsDigimon(target)
        && target.Suspended is Position.Suspended;

    private bool IsAbleToPayAttackCost(GameCharacter character) =>
        characterQueryService.IsCanSuspend(character);

    private bool PayAttackCost(GameCharacter character) =>
        IsAbleToPayAttackCost(character) && atomicActionService.Suspend(character);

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

    public void ProceedToBattle() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Battle);

    public void ProceedToPiercingCheck() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.PiercingCheck);
    
    public void ProceedToSecurity() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.RevealSecurity);

    public void ProceedToSecurityBattle() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.SecurityBattle);

    public void ProceedToPlayer() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Player);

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
        abilityService.ResetAbilities(ResetEvent.AttackEnd);
        return gameStateRepository.FinishAttack();
    }
}
