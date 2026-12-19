namespace DCLib.Core.Rules.GameplayServices.Attack;

using AbilityStateServices.QuickAbility;
using Abstractions.Exceptions;
using Abstractions.Services.GameMessageService;
using Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Data.Types;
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
using DerivedAbilityServices.Activate;
using InterruptiveHandler;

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
    private readonly IGameMessageService gameMessageService;
    private readonly IInterruptiveHandler interruptiveHandler;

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
        IResetService resetService,
        IGameMessageService gameMessageService,
        IInterruptiveHandler interruptiveHandler)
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
        this.gameMessageService = gameMessageService;
        this.interruptiveHandler = interruptiveHandler;
    }

    public Task ActivateCounterEffect(Player defendingPlayer, GameCharacter? attacker,  Player attackingPlayer, CancellationToken cancellationToken = default)
    {
        var counterProps = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Counter],
            TargetCharacters = attacker is not null ? [attacker.Id] : [],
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
    
    public async Task BlockWithTarget(GameCharacter blocker, CancellationToken cancellationToken)
    {
        if (!CanBlockWithTarget(blocker))
        {
            // As the blocker is unable to block this attack, nothing will happen.
            return;
        }

        var blockingPlayer = queryCharacterService.GetController(blocker.Id);
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.Block],
            TargetCharacters = [blocker.Id],
            TargetPlayer = null,
            ReasonPlayer = blockingPlayer,
            EventReason = Reason.Rule
        };
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction || interruptResult.CancelledOnCharacters.Contains(blocker.Id))
        {
            // The blocking operation was cancelled, so nothing else can happen.
            return;
        }
        
        abilityActivateService.SetExecutingProcedure(TriggerEvent.Block, blockingPlayer);
        if (!await characterActionService.Suspend(blocker, Reason.Rule | Reason.Block, cancellationToken: cancellationToken))
        {
            // Suspending failed, so the block cannot happen.
            return;
        }
        
        gameStateRepository.SetAttackTarget(blocker.Id);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(eventProperties, cancellationToken);
    }

    public bool CanBlockWithTarget(GameCharacter blocker)
    {
        var attackState = gameStateRepository.GetAttackState();
        if (attackState is null)
        {
            // There is no attack under-way, so it cannot block.
            return false;
        }

        var (attacker, target, _, _, _, defender) = attackState.Deconstruct();
        if (queryCharacterService.GetController(blocker.Id) != defender || target == blocker.Id || attacker is null
            || !queryCharacterService.IsCanSuspend(blocker, null, Reason.Block | Reason.Rule))
        {
            // A blocker can only block for its own player.
            // A blocker cannot block if it is its own target.
            // if the attacker has already been removed, the block-step will be skipped.
            // A blocker must be able to suspend in order to block.
            return false;
        }

        if (!appliedEffectService.ExistsAppliedEffectFor(blocker.Id, [AppliedEffect.Block], null, attacker, null, null, Reason.None))
        {
            // The character must have the blocker effect to enable it to block.
            return false;
        }

        if (appliedEffectService.ExistsAppliedEffectFor(attacker.Value, [AppliedEffect.CannotRedirect], null, blocker.Id, defender, null, Reason.Rule | Reason.Block))
        {
            // If the attacker has an effect that makes its own attack unable to redirected, nothing can block.
            return false;
        }

        // The blocker must be able to suspend and must not be affected by an effect preventing it from blocking.
        return !appliedEffectService.ExistsAppliedEffectFor(
            blocker.Id,
            [AppliedEffect.CannotBlock],
            null,
            attacker.Value,
            null,
            null,
            Reason.Block | Reason.Rule);
    }

    /// <summary>
    /// Declares an attack on a Digimon, whether the rules or an effect is declaring it.
    /// </summary>
    /// <remarks>
    /// An attack declared by an effect only needs an opposing Digimon as its target, so the target does not have to be suspended.
    /// </remarks>
    public Task<bool> DeclareAttackOnCharacter(GameCharacter attacker, GameCharacter attackTarget, CancellationToken cancellationToken = default) =>
        DeclareAttack(attacker, attackTarget, null, cancellationToken);

    public Task<bool> DeclareAttackOnPlayer(GameCharacter attacker, Player targetPlayer, CancellationToken cancellationToken = default) =>
        DeclareAttack(attacker, null, targetPlayer, cancellationToken);

    private async Task<bool> DeclareAttack(
        GameCharacter attacker,
        GameCharacter? attackTarget,
        Player? targetPlayer,
        CancellationToken cancellationToken)
    {
        // The reason is read first, so that the interrupts and the attack's triggers record what caused the attack (an effect, or the rules).
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        if (!IsAbleToDeclareAttack(attacker, attackTarget, targetPlayer, reason))
        {
            return false;
        }

        var attackingPlayer = gameFieldRepository.GetCharacterController(attacker.Id)
            ?? throw new InvalidGameStateException("Could not find controller for character.");
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.AttackDeclaration],
            TargetCharacters = attackTarget is null
                ? [attacker.Id]
                : [attacker.Id, attackTarget.Id],
            TargetCards = [],
            TargetPlayer = targetPlayer,
            // If there is no reason, it is because an attack was done via a game state action which is a rule.
            EventReason = reason is Reason.None ? Reason.Rule : reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer ?? attackingPlayer,
        };

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction || interruptResult.CancelledOnCharacters.Contains(attacker.Id)
            || (attackTarget is not null && interruptResult.CancelledOnCharacters.Contains(attackTarget.Id)))
        {
            return false;
        }

        // Paying the attack cost and starting the attack are a procedure done by the rules for the attacking player, even if an effect declared the attack.
        // The event above keeps the effect as its reason, as it records what caused the attack.
        abilityActivateService.SetExecutingProcedure(TriggerEvent.AttackDeclaration, attackingPlayer);
        try
        {
            if (!await characterActionService.Suspend(attacker, cancellationToken: cancellationToken))
            {
                return false;
            }

            var started = attackTarget is not null
                ? gameStateRepository.StartAttack(
                    attacker.Id,
                    attackingPlayer,
                    attackTarget.Id,
                    gameFieldRepository.GetCharacterController(attackTarget.Id)
                        ?? throw new InvalidGameStateException("Could not find controller for character."))
                : gameStateRepository.StartAttack(attacker.Id, attackingPlayer, targetPlayer!.Value);
            if (!started)
            {
                return false;
            }
        }
        finally
        {
            abilityActivateService.SetProcedureAsFinished();
        }

        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(eventProperties, cancellationToken);
        return true;
    }

    private bool IsAbleToDeclareAttack(GameCharacter attacker, GameCharacter? attackTarget, Player? targetPlayer, Reason reason)
    {
        if (attackTarget is null)
        {
            return targetPlayer is not null && IsAbleToAttackPlayer(attacker, true);
        }

        // An effect names its target, so it only needs the attacker to be able to attack, and the target to be an opposing Digimon.
        return reason.HasFlag(Reason.Effect)
            ? CanAttackerDeclareAttack(attacker) && IsOpposingDigimon(attacker, attackTarget)
            : IsAbleToAttackTarget(attacker, attackTarget);
    }

    public async Task<bool> SelectAndDeclareAttack(
        GameCharacter attacker,
        Func<GameCharacterId, bool>? filter,
        bool canTargetPlayer,
        CancellationToken cancellationToken = default)
    {
        if (!CanAttackerDeclareAttack(attacker))
        {
            return false;
        }

        var attackingPlayer = queryCharacterService.GetController(attacker.Id);
        var defendingPlayer = Player.InvertPlayer(attackingPlayer);

        // Materialised before the first await: the filter can be a script callback.
        var options = gameFieldRepository.GetCharactersInBattleArea(defendingPlayer)
            .Where(target => filter?.Invoke(target) ?? true)
            .Select(queryCharacterService.GetCharacter)
            .Where(target => IsAbleToAttackTarget(attacker, target))
            .Select(target => new AttackAction(attacker.Id, target.Id))
            .ToList();
        if (canTargetPlayer && IsAbleToAttackPlayer(attacker, true))
        {
            options.Add(new AttackAction(attacker.Id, null));
        }

        if (options.Count == 0)
        {
            return false;
        }

        var chosen = options.Count == 1
            ? options[0]
            : await gameMessageService.ChooseOpenGameStateAction(attackingPlayer, options, cancellationToken) as AttackAction;
        if (chosen is null || !options.Contains(chosen))
        {
            throw new InvalidGameOperationException("The chosen action is not one of the attacks that were offered.");
        }

        return chosen.AttackTargetId is { } targetId
            ? await DeclareAttackOnCharacter(attacker, queryCharacterService.GetCharacter(targetId), cancellationToken)
            : await DeclareAttackOnPlayer(attacker, defendingPlayer, cancellationToken);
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
                .Select(target => (CharacterIdentifier: attacker.Id, (GameCharacterId?)target.Id));

            return IsAbleToAttackPlayer(attacker)
                ? [(attacker.Id, null), ..characterTargets]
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
        return gameFieldRepository.GetCharactersInBattleArea(targetPlayer)
            .Select(queryCharacterService.GetCharacter)
            .Where(CanBlockWithTarget)
            .Select(c => c.Id);
    }

    public bool EnablePiercingChecks() => gameStateRepository.SetAttackPiercingApplied();

    /// <summary>
    /// Changes the attack in progress to target a Digimon, as an effect does, so it does not have to be suspended.
    /// </summary>
    /// <param name="newTarget">A Digimon of the defending player in the battle area.</param>
    /// <returns><c>false</c> if the target of the attack in progress cannot be changed to this character.</returns>
    public bool ChangeAttackTarget(GameCharacter newTarget)
    {
        var attackState = gameStateRepository.GetAttackState();
        if (attackState is null || attackState.Step >= AttackStep.Battle || attackState.Attacker is null)
        {
            // We cannot change the target if we've already reached the battle step.
            return false;
        }

        var attacker = queryCharacterService.GetCharacter(attackState.Attacker.Value);
        if (!IsOpposingDigimon(attacker, newTarget))
        {
            // The new target must be an opposing Digimon.
            return false;
        }
        
        // TODO: Check that the attacker does not have an effect that prevents its attack target from being changed.

        // We do not need to check effects that prevent attacking, as those effects do not affect changing attack targets.
        gameStateRepository.SetAttackTarget(newTarget.Id);
        return true;
    }

    /// <summary>
    /// Changes the attack in progress to target the defending player.
    /// </summary>
    /// <param name="newTarget">The defending player.</param>
    /// <returns><c>false</c> if the target of the attack in progress cannot be changed to this player.</returns>
    public bool ChangeAttackTarget(Player newTarget)
    {
        var attackState = gameStateRepository.GetAttackState();
        if (attackState is null || attackState.Step >= AttackStep.Battle || attackState.Attacker is null)
        {
            // We cannot change the target if we've already reached the battle step.
            return false;
        }

        if (attackState.AttackingPlayer == newTarget)
        {
            // A check to avoid letting the Digimon attack its controller.
            return false;
        }
        
        // TODO: Check that the attacker doesn't have an effect that stops its attack target from changing.

        gameStateRepository.SetAttackTarget(newTarget);
        return true;
    }

    public async Task RemoveSecurityCard(GameCard card, Player attackingPlayer, CancellationToken cancellationToken)
    {
        gameStateRepository.SetAttackSecurityCheck(card);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.SecurityRemoved],
            TargetCards = [card.GlobalId],
            TargetPlayer = gameFieldRepository.GetCardController(card.GlobalId),
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Battle
        }, cancellationToken);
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
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvents = [TriggerEvent.WinBattle],
                TargetCharacters = [ battleWinner.Id ],
                EventReason = Reason.Battle | Reason.Rule,
            }, cancellationToken);
        }
        
        // Trigger end of battle effects.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster( new EventProperties
        {
            TriggerEvents = [TriggerEvent.EndOfBattle],
            TargetCharacters = [attacker.Id, attackTarget.Id],
            EventReason = Reason.Battle,
        }, cancellationToken);
        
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
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvents = [TriggerEvent.WinBattle],
                TargetCards = [topSecurityCard.GlobalId],
                EventReason = Reason.Battle
            }, cancellationToken);
        } 
        else if (targetPower < attackerPower)
        {
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvents = [TriggerEvent.WinBattle],
                TargetCharacters = [attacker.Id],
                EventReason = Reason.Battle
            }, cancellationToken);
        }
        else
        {
            await moveZoneService.DeleteCharacters([attacker], Reason.Battle, cancellationToken);
        }
        
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.EndOfBattle],
            TargetCharacters = [attacker.Id],
            EventReason = Reason.Battle
        }, cancellationToken);
        
        resetService.ResetAllForEvent(ResetEvent.BattleEnd);
        return true;
    }

    /// <summary>
    /// Reveals the next available security card and resolves its security abilities.
    /// A Digimon remains in Security until its security battle has finished.
    /// </summary>
    /// <param name="attackingPlayer">The player performing the security check.</param>
    /// <param name="defendingPlayer">The player whose security is checked.</param>
    /// <param name="cancellationToken">Cancels the security check.</param>
    /// <returns>The security card that was checked, or <c>null</c> if no available card remains.</returns>
    public async Task<GameCard?> PerformSecurityCheck(Player attackingPlayer, Player defendingPlayer, CancellationToken cancellationToken = default)
    {
        var topSecurityCard = queryFieldService
            .GetMatchingCards(defendingPlayer, Location.Security, Location.Unknown)
            .FirstOrDefault();
        if (topSecurityCard is null)
        {
            return null;
        }
        
        moveZoneService.RevealCards([topSecurityCard.GlobalId]);
        await RemoveSecurityCard(topSecurityCard, attackingPlayer, cancellationToken);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.SecurityRemoved],
            TargetCards = [topSecurityCard.GlobalId],
            TargetPlayer = defendingPlayer,
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Rule,
        }, cancellationToken);
        
        // Abilities triggered by the activated security effect take priority over the effects triggered by removing a security.
        // So we add the effects triggered by the security removal first to the stack. Effects triggered by the [Security] effect
        // will be added after this call.
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                
        // Forcefully activate all [Security] effects, player chooses order.
        var securityProps = new EventProperties
        {
            TriggerEvents = [TriggerEvent.SecurityRemoved],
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

        if (!topSecurityCard.CardData.CardType.HasFlag(CardTypes.Digimon)
            && gameFieldRepository.GetCardLocation(topSecurityCard.GlobalId).HasFlag(Location.Security))
        {
            moveZoneService.TrashCards([topSecurityCard], Reason.Rule);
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
        return securityCard.CardData.Dp; 
    }

    /// <summary>
    /// Whether the character can declare an attack at all, whatever the target.
    /// </summary>
    /// <param name="attacker">The character that would attack.</param>
    /// <param name="checkAttackCost">Whether the character must also be able to pay for the attack by suspending.</param>
    /// <returns><c>false</c> while another attack is underway, or if this character cannot attack.</returns>
    public bool CanAttackerDeclareAttack(GameCharacter attacker, bool checkAttackCost = true) =>
        gameStateRepository.GetAttackState() is null
        && queryCharacterService.IsLocation(attacker, Location.BattleArea)
        && queryCharacterService.IsAbleToAttack(attacker, checkAttackCost);

    public bool IsAbleToAttackPlayer(GameCharacter attacker, bool checkAttackCost = false)
    {
        if (!CanAttackerDeclareAttack(attacker, checkAttackCost))
        {
            return false;
        }

        // Make sure no effects stop the charater from attacking a player.
        var attackedPlayer = Player.InvertPlayer(queryCharacterService.GetController(attacker.Id));
        return !appliedEffectService.ExistsAppliedEffectFor(
                attacker.Id,
                [AppliedEffect.CannotAttack],
                null,
                null,
                attackedPlayer,
                null,
                Reason.None);
    }

    public bool IsAbleToAttackTarget(GameCharacter attacker, GameCharacter target, bool checkAttackCost = true)
    {
        if (!CanAttackerDeclareAttack(attacker, checkAttackCost) || !IsOpposingDigimon(attacker, target))
        {
            // Check that the attacker can attack at all first, and that the attack target is an opposing Digimon as these are cheap checks.
            return false;
        }

        if (target.Suspended is Position.Unsuspended && appliedEffectService.GetAppliedEffectsFor(attacker.Id, AppliedEffect.CanAttackUnsuspended)
            .All(a => appliedEffectService.GetAbilityValue(a, null, target.Id, null, null, Reason.None) is null or 0))
        {
            // If the Digimon is unsuspended, an effect needs to be applied that allows it to attack that unsuspended Digimon.
            return false;
        }
        
        // Make sure that no effects exist that stop it from attacking the Digimon.
        return !appliedEffectService.ExistsAppliedEffectFor(
            attacker.Id,
            [AppliedEffect.CannotAttack],
            null,
            target.Id,
            null,
            null,
            Reason.None);
    }

    private bool IsOpposingDigimon(GameCharacter attacker, GameCharacter target) =>
        queryCharacterService.IsDigimon(target)
        && queryCharacterService.IsLocation(target, Location.BattleArea)
        && queryCharacterService.GetController(target.Id) != queryCharacterService.GetController(attacker.Id);

    /// <summary>
    /// Moves the attack to a later step. An attack can skip steps but cannot go backwards, so a step that is the current
    /// step or an earlier one is refused and the attack stays where it is.
    /// </summary>
    /// <remarks>
    /// The one step change that is allowed to go backwards, returning to <see cref="AttackStep.RevealSecurity"/> for another
    /// security check, does not use this method and calls the repository directly.
    /// </remarks>
    /// <param name="nextStep">The step to move to.</param>
    /// <returns>If the attack moved to <paramref name="nextStep"/>.</returns>
    private bool AdvanceForwardToAttackStep(AttackStep nextStep)
    {
        var attackState = gameStateRepository.GetAttackState();
        if (attackState is null || attackState.Step >= nextStep)
        {
            return false;
        }

        return gameStateRepository.AdvanceToAttackStep(nextStep);
    }

    public async Task ProceedToCounterStep(Player attackingPlayer, CancellationToken cancellationToken)
    {
        AdvanceForwardToAttackStep(AttackStep.Counter);
        var attacker = gameStateRepository.GetAttackState()?.Attacker;
        GameCharacterId[] targetCharacters = attacker is not null
            ? [attacker.Value]
            : [];
        
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Counter],
            TargetCharacters = targetCharacters,
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.None
        }, cancellationToken);
    }

    public void ProceedToBlockerStep() => AdvanceForwardToAttackStep(AttackStep.Blocker);

    public void ProceedToPiercingCheck() => AdvanceForwardToAttackStep(AttackStep.PiercingCheck);

    public void ProceedToSecurityBattle() => AdvanceForwardToAttackStep(AttackStep.SecurityBattle);

    public async Task ProceedByResolvingAttackTarget(GameCharacterId? attacker, Player attackingPlayer)
    {
        // Check that there is a character attack target character selected, if there is move to the Battle Step.
        // If there is not, check that the attack target player has security, if there is move to Security.
        // If there is not, move to Player which declares the attacking player has won the game.
        var attackState = gameStateRepository.GetAttackState();
        if (attackState?.Target is not null)
        {
            // Proceed to performing battle between attacker and target.
            AdvanceForwardToAttackStep(AttackStep.Battle);
        }
        else if (attackState?.TargetPlayer is not null)
        {
            // If there is no security, 
            // Proceed to registering the victory condition.
            // Proceed to performing securities.
            var nextAttackStep = HasSecurity(attackState.TargetPlayer.Value)
                ? AttackStep.RevealSecurity
                : AttackStep.Player;
            AdvanceForwardToAttackStep(nextAttackStep);
        }
        else
        {
            // The attack has no targets at all, we should simply end the attack.
            await ProceedToEndOfAttack(attacker, attackingPlayer);
        }
    }

    public async Task ProceedByResolvingPiercing(GameCharacterId? attackingCharacter, Player attackingPlayer)
    {
        if (gameStateRepository.GetAttackState()?.PiercingApplied is true)
        {
            // If piercing for this attack has been enabled, proceed to revealing security.
            AdvanceForwardToAttackStep(AttackStep.RevealSecurity);
            return;
        }
        
        // End the attack if there is no piercing.
        await ProceedToEndOfAttack(attackingCharacter, attackingPlayer);
    }

    public async Task ProceedByCheckingSecurityAttack(GameCharacter? attacker, Player attackingPlayer, Player defendingPlayer)
    {
        // An attacker that has left the Battle Area (for example deleted by the [Security] effect it just revealed) can no longer check security,
        // so the attack ends instead of returning to reveal another security.
        if (attacker is null || !queryCharacterService.IsLocation(attacker, Location.BattleArea))
        {
            await ProceedToEndOfAttack(attacker?.Id, attackingPlayer);
            return;
        }

        var securityAttack = queryCharacterService.GetSecurityAttack(attacker);
        var securityCheckCount = gameStateRepository.GetAttackState()?.SecurityCheckCount
            ?? throw new InvalidGameStateException("Attack state is not set up.");

        if (securityAttack > securityCheckCount && HasSecurity(defendingPlayer))
        {
            // Return back to revealing a new security.
            // This is the only place an attack moves to an earlier step, so it bypasses the forward-only check on purpose.
            gameStateRepository.AdvanceToAttackStep(AttackStep.RevealSecurity);
            return;
        }
                
        await ProceedToEndOfAttack(attacker.Id, attackingPlayer);
    }

    public void ProceedToSecurityConcluded() =>
        AdvanceForwardToAttackStep(AttackStep.SecurityChecksFinished);

    public async Task ProceedToEndOfAttack(GameCharacterId? attackingCharacter, Player attackingPlayer)
    {
        AdvanceForwardToAttackStep(AttackStep.EndOfAttack);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.EndOfAttack],
            TargetCharacters = attackingCharacter is not null ? [attackingCharacter.Value] : [],
            ReasonPlayer = attackingPlayer,
            EventReason = Reason.Rule,
        });
    }

    public void ProceedToAttackCleanup() =>
        AdvanceForwardToAttackStep(AttackStep.AttackCleanup);

    public bool FinishAttack()
    {
        return gameStateRepository.FinishAttack();
    }

    private bool HasSecurity(Player defendingPlayer)
    {
        return queryFieldService.IsExistingCards(defendingPlayer, Location.Security, Location.Unknown);
    }
}
