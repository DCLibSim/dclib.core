namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Models;
using Abstractions.Services.CharacterService;
using Abstractions.Types;
using Data.Types;
using DerivedQueryServices.Characters;

internal sealed class CharacterService : ICharacterService
{
    private readonly IQueryCharacterService queryCharacterService;

    public CharacterService(IQueryCharacterService queryCharacterService)
    {
        this.queryCharacterService = queryCharacterService;
    }

    public Player GetController(GameCharacterId characterId)
    {
        return queryCharacterService.GetController(characterId);
    }

    public IReadOnlyList<GameCardId> GetDigivolutionCards(GameCharacterId characterId) =>
        queryCharacterService.GetCharacter(characterId).DigivolutionCards.AsReadOnly();

    public GameCardId GetTopCard(GameCharacterId characterId) => queryCharacterService.GetCharacter(characterId).TopCard;

    public bool IsLocation(GameCharacterId characterId, Location location)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.IsLocation(character, location);
    }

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
}