namespace DCLib.Core.Rules.DerivedQueryServices.Characters;

using AbilityStateServices.AppliedEffect;
using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using Data.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;

internal sealed class QueryCharacterService : IQueryCharacterService
{
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IGameCardRepository cardRepository;
    private readonly IGameCharacterRepository characterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public QueryCharacterService(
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
    
    public CardTypes GetCardTypes(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
                      ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");
        var cardTypes = topCard.CardData.CardType;

        // Add any card types granted by applied effects.
        var addTypeEffects = appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.AddCardTypes);

        return addTypeEffects
            .Select(e =>
                appliedEffectService.GetAbilityValue(e, null, character.CharacterIdentifier, null, null, Reason.None))
            .OfType<int>()
            .Aggregate(cardTypes,
                (current,
                    evaluatedValue) => current | (CardTypes) evaluatedValue);
    }

    public GameCharacter GetCharacter(GameCharacterId characterId)
    {
        return characterRepository.Get(characterId)
               ?? throw new NullReferenceException($"Character {characterId} not found");
    }

    public GameCharacter? GetCharacterWithCardInStack(GameCardId gameCardId)
    {
        return characterRepository.GetCharacterFromCard(gameCardId);
    }

    public Colour GetColour(GameCharacter character)
    {
        // TODO: Check for applied effects that modify the colour of a character.
        var baseColour = cardRepository.Get(character.TopCard)?.CardData.CharacterColour
            ?? throw new InvalidGameStateException($"Top card of character {character.CharacterIdentifier} not found");
        return baseColour;
    }

    public Player GetController(GameCharacterId characterId)
    {
        return gameFieldRepository.GetCharacterController(characterId)
               ?? throw new InvalidGameStateException("Character not found or player for character not found.");
    }

    public int GetDp(GameCharacter character)
    {
        // If the character is not a Digimon, then we simply return -1 as it won't ever have a DP value.
        if (!IsDigimon(character))
        {
            return -1;
        }

        // Check if a new DP value is being created which overrides the existing DP value from the card.
        var createDpEffect = appliedEffectService.GetLastAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.CreateOriginalDp);
        var createDpValue = createDpEffect is not null && createDpEffect.Value is not null
            ? appliedEffectService.GetAbilityValue(createDpEffect,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None)
            : null;

        // If the evaluated value is less than 0, or null then we should not use it and just use the card's original DP instead. 
        var originalDp = createDpValue is >= 0
            ? createDpValue.Value
            : cardRepository.Get(character.TopCard)?.CardData.Dp ?? -1;

        // If the card still has no original DP then we return -1 as its DP cannot be changed.
        if (originalDp < 0)
        {
            return -1;
        }

        // Check if the Digimon has had its original DP changed.
        // If the changeDpValue is null then we should use the card's original DP.
        // If the changeDpValue is less than 0, then we treat it as having that much original DP.
        var changeDpEffect = appliedEffectService.GetLastAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.ChangeOriginalDp);
        var changeDpValue = changeDpEffect is not null
            ? appliedEffectService.GetAbilityValue(changeDpEffect,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None)
            : null;
        originalDp = changeDpValue ?? originalDp;

        // Get all effects that add or subtract a DP value, and get the total sum.
        // Abilities that don't return a value (have a no value function, or return null) should be treated as returning 0.
        var updateDpEffects = appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.UpdateDp);
        var total = updateDpEffects
            .Select(a => appliedEffectService.GetAbilityValue(a,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None) ?? 0)
            .DefaultIfEmpty(0)
            .Sum();

        // Get all effects that set a minimum DP value, and the highest value.
        var minimumDpEffects = appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.SetMinimumDp);
        var minimumDp = minimumDpEffects
            .Select(a => appliedEffectService.GetAbilityValue(
                a,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None) ?? 0)
            .DefaultIfEmpty(0)
            .Max();

        // A character cannot have negative DP, as 0 DP is enough to delete it already.
        return Math.Max(minimumDp,
            total + originalDp);
    }

    public int? GetLevel(GameCharacter character)
    {
        // TODO: Check any Applied Effects necessary that modify a character's level.
        // Noting, level modulation effeects do not currently exist in the game we want to implement them to avoid
        // unnecessary changes to the engine.
        var level = cardRepository.Get(character.TopCard)?.CardData.Level;
        // If the level is less than 1, that means the character does not have a level and is mapped to a card without it.
        return level is > 0
            ? level
            : null;
    }

    public int[] GetNames(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
            ?? throw new InvalidGameStateException($"Top card of character {character.CharacterIdentifier} not found");
        
        // TODO: Get card name aliases added by abilities.
        
        // TODO: Replace all rule-based card name aliases if a replace name applied effect is present.
        
        return [topCard.CardData.CardName];
    }

    public int GetMaximumLinks(GameCharacter character)
    {
        // Only Digimon can have a maximum link number.
        if (!IsDigimon(character))
        {
            return 0;
        }

        var updateLinkEffects = appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.UpdateMaximumLinks);
        var updateLinkTotal = updateLinkEffects
            .Select(a => appliedEffectService.GetAbilityValue(a,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None) ?? 0)
            .DefaultIfEmpty(0)
            .Sum();

        // A character cannot have negative links.
        return Math.Max(0,
            1 + updateLinkTotal);
    }

    public int? GetSecurityAttack(GameCharacter attacker)
    {
        if (!IsDigimon(attacker))
        {
            return null;
        }

        // A Digimon checks 1 security by default. Each applied effect adds to (or, when negative, subtracts from).
        // Abilities that don't return a value (have a no value function, or return null) should be treated as returning 0.
        var updateSecurityAttackEffects = appliedEffectService.GetAppliedEffectsForCharacter(attacker.CharacterIdentifier,
            AppliedEffect.UpdateSecurityAttack);
        var total = updateSecurityAttackEffects
            .Select(a => appliedEffectService.GetAbilityValue(a,
                null,
                attacker.CharacterIdentifier,
                null,
                null,
                Reason.None) ?? 0)
            .DefaultIfEmpty(0)
            .Sum();

        // While a Digimon can't check fewer than 0 cards, that is not the same as a character not being able to have negative security attack.
        // So we should allow negative security attack values.
        return 1 + total;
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
        if (!appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
                AppliedEffect.Block).Any()
            || appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
                AppliedEffect.CannotBlock).Any())
        {
            return false;
        }

        return IsCanSuspend(character);
    }

    public bool IsCanSuspend(GameCharacter character)
    {
        // Make sure character is either unsuspended and has no effects that prevent it from suspending.
        return character.Suspended is Position.Unsuspended
               && !appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
                   AppliedEffect.CannotSuspend).Any();
    }

    public bool IsDigimon(GameCharacter character)
    {
        // A Digimon is classified as a Character whose top card is either a Digimon card or Digi-Egg card.
        var topCard = cardRepository.Get(character.TopCard)
                      ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");
        var topCardType = topCard.CardData.CardType;
        if ((topCardType & (CardTypes.DigiEgg | CardTypes.Digimon)) != 0)
        {
            return true;
        }

        // Otherwise, we check the applied effects to see if the Digimon type has been added.
        // Simply loop through all of the applied effects to find the earliest return of a Digimon type as the return value.
        var addTypeEffects = appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.AddCardTypes);
        foreach (var addTypeEffect in addTypeEffects)
        {
            var evaluatedValue = appliedEffectService.GetAbilityValue(addTypeEffect,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None);
            if (evaluatedValue.HasValue && ((CardTypes) evaluatedValue.Value & CardTypes.Digimon) != 0)
            {
                return true;
            }
        }

        // As no applied effects have provided an additional Digimon type, the character is not a Digimon.
        return false;
    }

    public bool IsLocation(GameCharacter character, Location location)
    {
        // Check that the character is part of any passed in location.
        return (gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & location) > 0;
    }

    public bool IsRemoved(GameCharacterId characterId)
    {
        // A removed character is only kept until the next open game state.
        var character = characterRepository.Get(characterId);
        return character is null || IsLocation(character, Location.Removed);
    }

    public bool IsTamer(GameCharacter character)
    {
        var topCard = cardRepository.Get(character.TopCard)
                      ?? throw new NullReferenceException($"Top card of character {character.CharacterIdentifier} not found");
        if (topCard.CardData.CardType.HasFlag(CardTypes.Tamer))
        {
            return true;
        }

        // Otherwise, we check the applied effects to see if the Tamer type has been added.
        // Simply loop through all of the applied effects to find the earliest return of a Digimon type as the return value.
        var addTypeEffects = appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier,
            AppliedEffect.AddCardTypes);
        foreach (var addTypeEffect in addTypeEffects)
        {
            var evaluatedValue = appliedEffectService.GetAbilityValue(addTypeEffect,
                null,
                character.CharacterIdentifier,
                null,
                null,
                Reason.None);
            if (evaluatedValue.HasValue && ((CardTypes) evaluatedValue.Value).HasFlag(CardTypes.Tamer))
            {
                return true;
            }
        }

        // As no applied effects have provided an additional Digimon type, the character is not a Digimon.
        return false;
    }

    public bool IsValidCharacter(GameCharacter character)
    {
        // Digimon must have a DP value, including Tamers that are treated as Digimon.
        if (IsDigimon(character))
        {
            return GetDp(character) >= 0;
        }

        // Tamers do not need DP unless they are also treated as Digimon.
        if (IsTamer(character))
        {
            return true;
        }

        // A character must be either a Digimon or Tamer.
        return false;
    }
}