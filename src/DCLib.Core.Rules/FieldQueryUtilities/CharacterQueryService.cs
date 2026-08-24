namespace DCLib.Core.Rules.FieldQueryUtilities;

using Abstractions.Models;
using Abstractions.Types;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using StateServices;

internal sealed class CharacterQueryService
{
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IGameCardRepository cardRepository;
    private readonly IGameCharacterRepository characterRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public CharacterQueryService(
        IAppliedEffectService appliedEffectService,
        IGameCardRepository cardRepository,
        IGameCharacterRepository characterRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.appliedEffectService = appliedEffectService;
        this.cardRepository = cardRepository;
        this.characterRepository = characterRepository;
        this.gameFieldRepository = gameFieldRepository;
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

    public bool IsCanBlock(GameCharacter character)
    {
        var isBlocker = appliedEffectService.GetAppliedEffectsForCharacter(character, AppliedEffect.Block).Any();
        if (isBlocker)
        {
            return false;
        }

        var cannotBlockEffects = appliedEffectService.GetAppliedEffectsForCharacter(character, AppliedEffect.CannotBlock);
        if (cannotBlockEffects.Any())
        {
            return false;
        }

        // After checking other checks, make sure character can suspend or block without suspending.
        return IsCanSuspend(character);
    }
    
    public bool IsCanSuspend(GameCharacter character)
    {
        // Make sure character is either unsuspended and has no effects that prevent it from suspending.
        return character.Suspended is Position.Unsuspended && !appliedEffectService.GetAppliedEffectsForCharacter(character, AppliedEffect.CannotSuspend).Any();
    }
    
    public bool IsDigimon(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
            ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");

        // Check that the top card is either a Digimon or a Digi-Egg, as both are considered Digimon for the purpose of character type.
        var topCardType = topCard.CardData.CardType;
        return (topCardType & (CardTypes.DigiEgg | CardTypes.Digimon)) != 0;
    }

    public bool IsTamer(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
            ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");
        return topCard.CardData.CardType.HasFlag(CardTypes.Tamer);
    }
}