namespace DCLib.Core.Rules.FieldQueryUtilities;

using Abstractions.Models;
using Abstractions.Types;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;

internal sealed class CharacterQueryService
{
    private readonly IGameCardRepository cardRepository;
    private readonly IGameCharacterRepository characterRepository;

    public CharacterQueryService(
        IGameCardRepository cardRepository,
        IGameCharacterRepository characterRepository)
    {
        this.cardRepository = cardRepository;
        this.characterRepository = characterRepository;
    }

    public GameCharacter GetCharacter(GameCharacterId characterId)
    {
        return characterRepository.Get(characterId)
            ?? throw new NullReferenceException($"Character {characterId} not found");
    }
    
    public bool IsCanSuspend(GameCharacter character)
    {
        // TODO: Check against the continuous ability service, that it is not affected by an effect that prevents suspending.
        return character.Suspended is Position.Unsuspended;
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