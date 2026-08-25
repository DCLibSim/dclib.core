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

/// <summary>
/// Provides the functionality to check what attacks are legal and begin attacks.
/// </summary>
internal sealed class AttackService
{
    private readonly IAppliedEffectService appliedEffectService;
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
        
        var blockingPlayer = gameFieldRepository.GetCharacterController(blocker.CharacterIdentifier);
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Block,
            TargetCharacters = [blocker.CharacterIdentifier],
            TargetPlayer = blockingPlayer,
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

        if (!gameStateRepository.StartAttack(attacker.CharacterIdentifier, attackTarget.CharacterIdentifier))
        {
            return false;
        }

        AddAttackTriggers(attacker, [attackTarget.CharacterIdentifier], null);
        return true;
    }

    public bool DeclareAttackOnPlayer(GameCharacter attacker, Player targetPlayer)
    {
        if (!IsAbleToAttackPlayer(attacker, true) || !PayAttackCost(attacker))
        {
            return false;
        }

        if (!gameStateRepository.StartAttack(attacker.CharacterIdentifier, targetPlayer))
        {
            return false;
        }

        AddAttackTriggers(attacker, [], targetPlayer);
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

    public bool PerformBattle()
    {
        var attackState = gameStateRepository.GetAttackState();
        if (attackState?.Target is not { } targetId)
        {
            return false;
        }

        var attacker = gameCharacterRepository.Get(attackState.Attacker)
            ?? throw new InvalidOperationException($"Attacker {attackState.Attacker} was not found.");
        var target = gameCharacterRepository.Get(targetId)
            ?? throw new InvalidOperationException($"Attack target {targetId} was not found.");

        if (gameFieldRepository.GetCharacterLocation(attacker.CharacterIdentifier) != Location.BattleArea
            || gameFieldRepository.GetCharacterLocation(target.CharacterIdentifier) != Location.BattleArea)
        {
            return false;
        }

        // TODO: Allow comparing of other values, such as Digivolution Sources if any Digimon has Iceclad.
        // TODO: Create a GetDP method inside the CharacterQueryService.
        GameCharacter? battleWinner = null;
        var attackerPower = GetPower(attacker);
        var targetPower = GetPower(target);
        if (attackerPower < targetPower)
        {
            // TODO: Create a delete method instead, for more particular deletion.
            moveZoneService.TrashCharacter(attacker);
            battleWinner = target;
        } 
        else if (targetPower < attackerPower)
        {
            // TODO: Create a delete method instead, for more particular deletion.
            moveZoneService.TrashCharacter(target);
            battleWinner = attacker;
        }
        else
        {
            moveZoneService.TrashCharacter(attacker);
            moveZoneService.TrashCharacter(target);
        }
        
        if (battleWinner is not null)
        {
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = TriggerEvent.WinBattle,
                TargetCharacters = [ battleWinner.CharacterIdentifier ],
                EventReason = Reason.None
            });
        }

        return true;
    }

    private int GetPower(GameCharacter character)
    {
        // TODO: Change this to get DP directly from the Character, rather than the Card. The DP can be impacted by applied effects as well.
        var card = gameCardRepository.Get(character.TopCard)
            ?? throw new InvalidOperationException($"Top card {character.TopCard} was not found.");
        return card.CardData.DP;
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
        IEnumerable<GameCharacterId> targetCharacters,
        Player? targetPlayer)
    {
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.AttackDeclaration,
            EventReason = Reason.Rule,
            ReasonAbility = null,
            ReasonPlayer = gameFieldRepository.GetCharacterController(attacker.CharacterIdentifier),
            TargetCharacters = targetCharacters,
            TargetCards = [],
            TargetPlayer = targetPlayer,
        });
    }

    public void ProceedToCounterStep()
    {
        gameStateRepository.AdvanceToAttackStep(AttackStep.Counter);
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Counter,
            EventReason = Reason.None
        });
    }

    public void ProceedToBlockerStep() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Blocker);

    public void ProceedToBattle() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Battle);

    public void ProceedToSecurity() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Security);

    public void ProceedToPlayer() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.Player);

    public void ProceedToEndOfAttack() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.EndOfAttack);

    public void ProceedToAttackCleanup() =>
        gameStateRepository.AdvanceToAttackStep(AttackStep.AttackCleanup);

    public bool FinishAttack() =>
        gameStateRepository.FinishAttack();
}
