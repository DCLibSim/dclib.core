namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.CharacterService;
using Abstractions.Types;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using AtomicActions;

/// <inheritdoc />
internal sealed class CharacterService : ICharacterService
{
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly MoveZoneService moveZoneService;

    public CharacterService(
        IGameCharacterRepository gameCharacterRepository,
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        MoveZoneService moveZoneService)
    {
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.moveZoneService = moveZoneService;
    }

    public Player GetController(GameCharacterId character)
    {
        return gameFieldRepository.GetCharacterController(character)
            ?? throw new InvalidOperationException($"Character with id {character} is not on the field, so it has no controller.");
    }

    public bool DigivolveCharacter(GameCharacterId characterId, GameCardId cardId, Player reasonPlayer)
    {
        return moveZoneService.DigivolveCharacter(characterId, cardId);
    }

    public GameCharacterId PlayCharacter(Player reasonPlayer, GameCardId gameCardId, Location location)
    {
        var gameCard = gameCardRepository.Get(gameCardId)
            ?? throw new NullReferenceException($"Card with id {gameCardId} not found.");

        var character = moveZoneService.CreateCharacter(gameCard, reasonPlayer, location)
            ?? throw new InvalidOperationException($"Failed to create character from card {gameCardId}.");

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

    public bool? IsTamer(GameCharacterId characterId)
    {
        var character = gameCharacterRepository.Get(characterId);
        var topCard = character?.TopCard is not null ? gameCardRepository.Get(character.TopCard) : null;
        return topCard?.CardData.CardType.HasFlag(CardTypes.Tamer);
    }
}