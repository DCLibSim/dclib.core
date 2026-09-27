namespace DCLib.Core.Rules.FieldQueryUtilities;

using Abstractions.Models;
using Abstractions.Types;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;
using StateServices;

internal sealed class CharacterQueryService
{
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IGameCardRepository cardRepository;
    private readonly IGameCharacterRepository characterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private IGameStateRepository gameStateRepository;

    public CharacterQueryService(
        IAppliedEffectService appliedEffectService,
        IGameCardRepository cardRepository,
        IGameCharacterRepository characterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.appliedEffectService = appliedEffectService;
        this.cardRepository = cardRepository;
        this.characterRepository = characterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public GameCharacter GetCharacter(GameCharacterId characterId)
    {
        return characterRepository.Get(characterId)
            ?? throw new NullReferenceException($"Character {characterId} not found");
    }

    public Player GetController(GameCharacter character)
    {
        return gameFieldRepository.GetCharacterController(character.CharacterIdentifier)
            ?? throw new InvalidOperationException("Character not found or player for character not found.");
    }
    
    public bool IsAbleToAttack(GameCharacter character, bool checkAttackCost = true) =>
        gameFieldRepository.GetCharacterController(character.CharacterIdentifier) == gameStateRepository.GetTurnPlayer()
        && IsDigimon(character)
        && (!checkAttackCost || IsAbleToPayAttackCost(character));

    public bool IsAbleToPayAttackCost(GameCharacter character)
    {
        // TODO: Check against the applied effects, whether the 
        return IsCanSuspend(character);
    }

    public bool IsCanBlock(GameCharacter character)
    {
        if (!appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier, AppliedEffect.Block).Any()
            || appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier, AppliedEffect.CannotBlock).Any())
        {
            return false;
        }

        return IsCanSuspend(character);
    }

    public bool IsCanSuspend(GameCharacter character)
    {
        // Make sure character is either unsuspended and has no effects that prevent it from suspending.
        return character.Suspended is Position.Unsuspended
            && !appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier, AppliedEffect.CannotSuspend).Any();
    }

    public bool IsDigimon(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
            ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");
        var topCardType = topCard.CardData.CardType;
        return (topCardType & (CardTypes.DigiEgg | CardTypes.Digimon)) != 0;
    }
    
    public bool IsLocation(GameCharacter character, Location location)
    {
        // Check that the character is part of any passed in location.
        return (gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & location) > 0;
    }

    public bool IsTamer(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
            ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");
        return topCard.CardData.CardType.HasFlag(CardTypes.Tamer);
    }

    public int? GetSecurityAttack(GameCharacter attacker)
    {
        if (!IsDigimon(attacker))
        {
            return null;
        }
        
        // TODO: Check the applied effects on the character that increase or decrease the security attack.
        return 1;
    }
}
