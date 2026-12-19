namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Models;
using Abstractions.Services.CharacterService;
using Abstractions.Types;
using AtomicActions.Move;
using Data.Types;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using GameplayServices.Attack;

internal sealed class CharacterService : ICharacterService
{
    private readonly AttackService attackService;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;

    public CharacterService(
        AttackService attackService,
        MoveZoneService moveZoneService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService)
    {
        this.attackService = attackService;
        this.moveZoneService = moveZoneService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
    }

    public bool AddAsTopCard(GameCharacterId characterId, GameCardId cardId) =>
        moveZoneService.DigivolveCharacter(
            queryCharacterService.GetCharacter(characterId),
            queryCardService.GetCardById(cardId));

    public bool AddAsLinkedCard(GameCharacterId characterId, GameCardId cardId)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetMaximumLinks(character) > 0
            && moveZoneService.LinkCardsToCharacter([queryCardService.GetCardById(cardId)], character) == 1;
    }

    public async Task<bool> LinkCharacterToCharacter(
        GameCharacterId characterId,
        GameCharacterId otherCharacterId,
        CancellationToken cancellationToken = default)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetMaximumLinks(character) > 0
            && await moveZoneService.LinkCharacterToCharacter(
                character,
                queryCharacterService.GetCharacter(otherCharacterId),
                cancellationToken);
    }

    public IReadOnlyList<GameCardId> GetLinkedCards(GameCharacterId characterId) =>
        queryCharacterService.GetCharacter(characterId).LinkedCards.ToList();

    public int GetMaximumLinks(GameCharacterId characterId) =>
        queryCharacterService.GetMaximumLinks(queryCharacterService.GetCharacter(characterId));

    public bool IsRemoved(GameCharacterId characterId) => queryCharacterService.IsRemoved(characterId);

    public bool AddToDigivolutionCard(GameCharacterId characterId, GameCardId cardId, int index = FieldIndex.Last) =>
        moveZoneService.AddCardToCharacterDigivolutionCard(
            queryCardService.GetCardById(cardId),
            queryCharacterService.GetCharacter(characterId),
            index);

    public GameCharacterId? CreateCharacter(GameCardId cardId, Player player, Location location) =>
        moveZoneService.CreateCharacter(queryCardService.GetCardById(cardId), player, location)?.CharacterIdentifier;

    public Task<bool> MergeCharacters(GameCharacterId intoId, GameCharacterId otherId, CancellationToken cancellationToken = default) =>
        moveZoneService.MergeCharacters(
            queryCharacterService.GetCharacter(intoId),
            queryCharacterService.GetCharacter(otherId),
            cancellationToken);

    public bool CanDeclareAttack(GameCharacterId characterId) =>
        attackService.CanAttackerDeclareAttack(queryCharacterService.GetCharacter(characterId));

    public bool CanAttackPlayer(GameCharacterId characterId) =>
        attackService.IsAbleToAttackPlayer(queryCharacterService.GetCharacter(characterId), checkAttackCost: true);

    public bool CanAttackTarget(GameCharacterId characterId, GameCharacterId targetId) =>
        attackService.IsAbleToAttackTarget(
            queryCharacterService.GetCharacter(characterId),
            queryCharacterService.GetCharacter(targetId));

    public Player GetController(GameCharacterId characterId)
    {
        return queryCharacterService.GetController(characterId);
    }

    public IReadOnlyList<GameCardId> GetDigivolutionCards(GameCharacterId characterId) =>
        queryCharacterService.GetCharacter(characterId).DigivolutionCards.AsReadOnly();

    public GameCardId GetTopCard(GameCharacterId characterId) => queryCharacterService.GetCharacter(characterId).TopCard;

    public Colour GetColour(GameCharacterId characterId)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetColour(character);
    }

    public int GetDp(GameCharacterId characterId)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetDp(character);
    }

    public int? GetLevel(GameCharacterId characterId)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetLevel(character);
    }

    public int[] GetNames(GameCharacterId characterId)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetNames(character);
    }
    
    public bool IsDigimon(GameCharacterId characterId) => queryCharacterService.IsDigimon(queryCharacterService.GetCharacter(characterId));

    public bool IsLocation(GameCharacterId characterId, Location location)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.IsLocation(character, location);
    }

    public bool IsSuspended(GameCharacterId characterId) => queryCharacterService.GetCharacter(characterId).Suspended is Position.Suspended;

    public bool IsTamer(GameCharacterId characterId) => queryCharacterService.IsTamer(queryCharacterService.GetCharacter(characterId));
}