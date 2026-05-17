namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.ICharacterService;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;

/// <inheritdoc />
internal sealed class CharacterService : ICharacterService
{
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameCardRepository gameCardRepository;

    public CharacterService(IGameCharacterRepository gameCharacterRepository, IGameCardRepository gameCardRepository)
    {
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameCardRepository = gameCardRepository;
    }
    
    public bool? IsDigimon(GameCharacterId characterId)
    {
        var character = gameCharacterRepository.Get(characterId);
        var topCard = character?.TopCard is not null ? gameCardRepository.Get(character.TopCard) : null;
        if (topCard is null)
        {
            return null;
        }

        var topCardType = topCard.CardData.CardType;
        
        // Check that the top card is either a Digimon or a DigiEgg, as both are considered Digimon for the purpose of character type.
        return (topCardType & (CardTypes.DigiEgg | CardTypes.Digimon)) != 0;
    }

    public bool? IsDigivolveable(GameCharacterId characterId)
    {
        // TODO: Temporarily, always return true as the condition for it to not be digivolveable is that it has an effect that prevents it from digivolving,
        // and we haven't implemented any such effects yet.
        return true;
    }

    public bool? IsTamer(GameCharacterId characterId)
    {
        var character = gameCharacterRepository.Get(characterId);
        var topCard = character?.TopCard is not null ? gameCardRepository.Get(character.TopCard) : null;
        return topCard?.CardData.CardType.HasFlag(CardTypes.Tamer);
    }
}