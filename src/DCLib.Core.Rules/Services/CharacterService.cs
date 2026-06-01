namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;
using Data.Types;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using AtomicActions;

/// <inheritdoc />
internal sealed class CharacterService : ICharacterService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly MoveZoneService moveZoneService;

    public CharacterService(
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        MoveZoneService moveZoneService)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.moveZoneService = moveZoneService;
    }

    public Player GetController(GameCharacter character)
    {
        return gameFieldRepository.GetCharacterController(character.CharacterIdentifier)
            ?? throw new InvalidOperationException($"Character with id {character.CharacterIdentifier} is not on the field, so it has no controller.");
    }

    public bool DigivolveCharacter(GameCharacter character, GameCard card, Player reasonPlayer)
    {
        return moveZoneService.DigivolveCharacter(character, card);
    }

    public GameCharacter PlayCharacter(Player reasonPlayer, GameCard gameCard, Location location)
    {
        var character = moveZoneService.CreateCharacter(gameCard, reasonPlayer, location)
            ?? throw new InvalidOperationException($"Failed to create character from card {gameCard.FieldId}.");

        return character;
    }

    public bool? IsDigimon(GameCharacter character)
    {
        var topCard = character?.TopCard is not null ? gameCardRepository.Get(character.TopCard) : null;
        if (topCard is null)
        {
            return null;
        }

        var topCardType = topCard.CardData.CardType;
        
        // Check that the top card is either a Digimon or a DigiEgg, as both are considered Digimon for the purpose of character type.
        return (topCardType & (CardTypes.DigiEgg | CardTypes.Digimon)) != 0;
    }

    public bool? IsTamer(GameCharacter character)
    {
        var topCard = character?.TopCard is not null ? gameCardRepository.Get(character.TopCard) : null;
        return topCard?.CardData.CardType.HasFlag(CardTypes.Tamer);
    }

    public bool? IsCanSuspend(GameCharacter character)
    {
        return character.Suspended == Position.Unsuspended;
    }

    public bool? IsSuspended(GameCharacter character)
    {
        return character.Suspended == Position.Suspended;
    }

}