namespace DCLib.Core.Rules.PublicServices;

using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using AtomicActions.Character;
using AtomicActions.Memory;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using BaseQueryServices.Field;
using DerivedAbilityServices.Activate;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using GameplayServices.Attack;
using GameplayServices.Play;
using GameplayServices.Procedure;
using GameplayServices.Selection;
using InterruptiveHandler;
using Repositories.GameStateRepository;

internal sealed class GameStateService : IGameStateService
{
    private readonly IAbilityActivateService abilityActivateService;
    private readonly AttackService attackService;
    private readonly ICharacterActionService characterActionService;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly IProcedureActionService procedureActionService;
    private readonly PlayCardService playCardService;
    private readonly IQueryFieldService queryFieldService;
    private readonly ISelectionService selectionService;
    private readonly IMemoryService memoryService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public GameStateService(
        IAbilityActivateService abilityActivateService,
        AttackService attackService,
        ICharacterActionService characterActionService,
        IGameStateRepository gameStateRepository,
        IInterruptiveHandler interruptiveHandler,
        MoveZoneService moveZoneService,
        IQueryAbilityService queryAbilityService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService,
        IProcedureActionService procedureActionService,
        PlayCardService playCardService,
        IQueryFieldService queryFieldService,
        ISelectionService selectionService,
        IMemoryService memoryService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.abilityActivateService = abilityActivateService;
        this.attackService = attackService;
        this.characterActionService = characterActionService;
        this.gameStateRepository = gameStateRepository;
        this.interruptiveHandler = interruptiveHandler;
        this.moveZoneService = moveZoneService;
        this.queryAbilityService = queryAbilityService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.procedureActionService = procedureActionService;
        this.playCardService = playCardService;
        this.queryFieldService = queryFieldService;
        this.selectionService = selectionService;
        this.memoryService = memoryService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public Task<int> Suspend(IEnumerable<GameCharacterId> characters, CancellationToken cancellationToken = default) =>
        characterActionService.Suspend([.. characters.Select(queryCharacterService.GetCharacter)], cancellationToken: cancellationToken);

    public Task<int> Unsuspend(IEnumerable<GameCharacterId> characters, CancellationToken cancellationToken = default) =>
        characterActionService.Unsuspend([.. characters.Select(queryCharacterService.GetCharacter)], cancellationToken: cancellationToken);

    public Task<bool> PerformProcedure(Player performingPlayer,
        GameCardId handler,
        TriggerEvent procedureType,
        Reason procedureReasonType,
        IEnumerable<GameCardId>? targetCards = null,
        IEnumerable<GameCharacterId>? targetCharacters = null,
        bool skipRequirements = false,
        int? overrideCost = null,
        CancellationToken cancellationToken = default) =>
        procedureActionService.SelectAndPerformProcedure(
            performingPlayer,
            handler,
            procedureType,
            procedureReasonType,
            targetCards ?? [],
            targetCharacters ?? [],
            skipRequirements,
            overrideCost,
            cancellationToken);

    public Task<int> DeleteCharacters(IEnumerable<GameCharacterId> characters, Reason reason, CancellationToken cancellationToken = default)
    {
        var charactersList = characters
            .Select(queryCharacterService.GetCharacter) 
            .ToList();
        return moveZoneService.DeleteCharacters(charactersList, reason, cancellationToken);
    }

    public Task<int> CharactersToHand(IEnumerable<GameCharacterId> characters, Reason reason, CancellationToken cancellationToken = default)
    {
        var charactersList = characters
            .Select(queryCharacterService.GetCharacter)
            .ToList();
        return moveZoneService.CharactersToHand(charactersList, reason, cancellationToken);
    }

    public Task<int> MoveCardsToHand(IEnumerable<GameCardId> cards, Reason reason, CancellationToken cancellationToken = default)
    {
        var gameCards = cards
            .Select(queryCardService.GetCardById)
            .ToList();
        return moveZoneService.AddToHand(gameCards, reason, cancellationToken);
    }

    public async Task<int> AddSecurity(
        IReadOnlyList<GameCardId> cards,
        Player player,
        Reason reason,
        int index = 0,
        CardFacing? facing = null,
        CancellationToken cancellationToken = default)
    {
        var gameCards = cards.Select(queryCardService.GetCardById).ToList();
        if (gameCards.FirstOrDefault(c => queryCardService.GetController(c) != player) is { } otherCard)
        {
            // The field repository moves a card within its controller's field only.
            throw new InvalidGameOperationException($"Card {otherCard.GlobalId} cannot be added to {player}'s security: it is controlled by another player.");
        }

        var allCards = cards.Select(queryCardService.GetCardById);
        return await moveZoneService.AddToSecurity(allCards, reason, index, facing ?? CardFacing.Default, cancellationToken);
    }

    public Task<int> DrawCards(Player player, int count, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return moveZoneService.DrawCards(player, count, cancellationToken);
    }

    public int RevealCards(IReadOnlyList<GameCardId> cards) => moveZoneService.RevealCards(cards).Count;

    public int UnrevealCards(IReadOnlyList<GameCardId> cards) => moveZoneService.UnrevealCards(cards);

    public GameCharacterId? GetAttackTarget() => gameStateRepository.GetAttackState()?.Target;

    public int TrashCards(IReadOnlyList<GameCardId> cards, Reason reason) =>
        moveZoneService.TrashCards(cards.Select(queryCardService.GetCardById).ToList(), reason);

    public bool PreventDeletion(GameCharacterId character) => interruptiveHandler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, character);

    public async Task<IReadOnlyList<GameCharacterId>> SelectTargetCharacter(
        Player player,
        Func<GameCharacterId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        int min,
        int max,
        IReadOnlyList<GameCharacterId> exclude,
        CancellationToken cancellationToken = default)
    {
        var selectableCharacters = queryFieldService.GetMatchingCharacters(
            player,
            playerLocation,
            opponentLocation,
            (character) => filterFunc(character.Id),
            exclude)
            .Select(c => c.Id)
            .ToList(); // Materialise once: the filter is a Lua callback and must not be re-run on every enumeration.
        return await selectionService.SelectCharacters(player, selectableCharacters, min, max, cancellationToken);
    }

    public async Task<IReadOnlyList<GameCardId>> SelectTargetCard(
        Player player,
        Func<GameCardId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        int min,
        int max,
        IReadOnlyList<GameCardId> exclude,
        CancellationToken cancellationToken = default)
    {
        var selectableCards = GetMatchingCards(player, filterFunc, playerLocation, opponentLocation, exclude).ToList();
        return await selectionService.SelectCards(player, selectableCards, min, max, cancellationToken);
    }

    public Task<IReadOnlyList<GameCardId>> SelectCardGroup(
        Player player,
        IReadOnlyList<GameCardId> from,
        Func<IReadOnlyList<GameCardId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default) =>
        selectionService.SelectCardGroup(player, from, groupCheck, min, max, cancellationToken);

    public Task<IReadOnlyList<GameCharacterId>> SelectCharacterGroup(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        Func<IReadOnlyList<GameCharacterId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default) =>
        selectionService.SelectCharacterGroup(player, from, groupCheck, min, max, cancellationToken);

    public async Task<bool> ActivateAbility(AbilityId abilityId, EventProperties eventProperties, CancellationToken cancellationToken = default)
    {
        var ability = queryAbilityService.GetRegisteredAbilityById(abilityId);
        return await abilityActivateService.ActivateAbility(ability, eventProperties, cancellationToken: cancellationToken);
    }

    public bool CanPayCost(Player player, int memoryCost) => gameStateRepository.CanPayCost(player, memoryCost);

    public IReadOnlyList<GameCharacterId> GetMatchingCharacters(
        Player player,
        Func<GameCharacterId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        IReadOnlyList<GameCharacterId> exclude)
    {
        // Materialised once: the filter is a Lua callback and must run while the calling script is still inside this call.
        return queryFieldService.GetMatchingCharacters(
                player,
                playerLocation,
                opponentLocation,
                character => filterFunc(character.Id),
                exclude)
            .Select(c => c.Id)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<GameCardId> GetMatchingCards(
        Player player,
        Func<GameCardId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        IReadOnlyList<GameCardId> exclude)
    {
        return queryFieldService.GetMatchingCards(
                player,
                playerLocation,
                opponentLocation,
                card => filterFunc(card.GlobalId),
                exclude)
            .Select(c => c.GlobalId)
            .ToList()
            .AsReadOnly();
    }
    
    public int GainMemory(Player player, int amount) => memoryService.GainMemory(player, amount);
    
    public bool EnablePiercing() => attackService.EnablePiercingChecks();

    public bool ChangeAttackTarget(GameCharacterId target) => attackService.ChangeAttackTarget(queryCharacterService.GetCharacter(target));

    public bool ChangeAttackTarget(Player target) => attackService.ChangeAttackTarget(target);

    public Task<bool> DeclareAttack(GameCharacterId attacker, GameCharacterId target, CancellationToken cancellationToken = default) =>
        attackService.DeclareAttackOnCharacter(
            queryCharacterService.GetCharacter(attacker),
            queryCharacterService.GetCharacter(target),
            cancellationToken);

    public Task<bool> DeclareAttack(GameCharacterId attacker, Player target, CancellationToken cancellationToken = default) =>
        target == Player.InvertPlayer(queryCharacterService.GetController(attacker))
            ? attackService.DeclareAttackOnPlayer(queryCharacterService.GetCharacter(attacker), target, cancellationToken)
            : Task.FromResult(false);

    public Task<bool> SelectAndDeclareAttack(
        GameCharacterId attacker,
        Func<GameCharacterId, bool>? filter,
        bool canTargetPlayer,
        CancellationToken cancellationToken = default) =>
        attackService.SelectAndDeclareAttack(
            queryCharacterService.GetCharacter(attacker),
            filter,
            canTargetPlayer,
            cancellationToken);

    public GameCharacterId? GetAttackingCharacter() => gameStateRepository.GetAttackState()?.Attacker;

    public int GetMemory(Player player) => gameStateRepository.GetMemory(player);

    public int GetReducedPaidCost(TriggerEvent trigger) => Math.Max(0, interruptiveHandler.GetInterruptiveReducePaidCost(trigger));

    public TurnPhase GetTurnPhase() => gameStateRepository.GetTurnPhase();

    public Player GetTurnPlayer() => gameStateRepository.GetTurnPlayer();
    
    public int LoseMemory(Player player, int amount) => memoryService.LoseMemory(player, amount);

    public Task<int> PlayCards(
        IReadOnlyList<GameCardId> cards,
        Player player,
        Location? location = null,
        int? overrideCost = null,
        CancellationToken cancellationToken = default) =>
        playCardService.PlayCards([.. cards.Select(queryCardService.GetCardById)], player, location, overrideCost, cancellationToken);

    public async Task RaiseEvent(EventProperties eventProperties, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventProperties);

        // TODO: Handle invalid cards or characters passed (null cards/characters) passed in via the event properties from the script.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(eventProperties, cancellationToken);
    }

    public bool ReducePaidCost(TriggerEvent trigger, int reduceBy) => interruptiveHandler.ReducePaidCost(trigger, reduceBy);

    public Task<IReadOnlyList<AbilityId>> SelectAbility(
        Player player,
        IReadOnlyList<AbilityId> abilities,
        int min,
        int max,
        CancellationToken cancellationToken = default) =>
        selectionService.SelectAbilities(player, abilities, min, max, cancellationToken);

    public bool SetMemory(Player player, int memory)
    {
        return memoryService.SetMemory(player, memory);
    }
}