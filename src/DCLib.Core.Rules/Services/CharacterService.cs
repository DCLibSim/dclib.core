namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.CharacterService;
using Abstractions.Types;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;

/// <inheritdoc />
internal sealed class CharacterService : ICharacterService
{
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public CharacterService(
        IGameCharacterRepository gameCharacterRepository,
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public Player GetController(GameCharacterId character)
    {
        return gameFieldRepository.GetCharacterController(character)
            ?? throw new InvalidOperationException($"Character with id {character} is not on the field, so it has no controller.");
    }

    public bool DigivolveCharacter(GameCharacterId characterId, GameCardId cardId, Player reasonPlayer)
    {
        var character = gameCharacterRepository.Get(characterId);
        if (character is null)
        {
            return false;
        }
        
        var currentTopCard = character.TopCard;
        gameCharacterRepository.AddTopCard(characterId, cardId);
        gameFieldRepository.MoveCard(cardId, Location.BattleArea | Location.TopCard);
        gameFieldRepository.MoveCard(currentTopCard, Location.BattleArea | Location.DigivolutionCard);
        return true;
    }

    public GameCharacterId PlayCharacter(Player reasonPlayer, GameCardId gameCardId, Location location)
    {
        var character = gameCharacterRepository.Create(gameCardId);
        gameFieldRepository.AddCharacter(reasonPlayer, character.CharacterIdentifier, location);
        gameFieldRepository.MoveCard(gameCardId, location | Location.TopCard);
        return character.CharacterIdentifier;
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