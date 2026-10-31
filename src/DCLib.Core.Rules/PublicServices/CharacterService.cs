namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Models;
using Abstractions.Services.CharacterService;
using DerivedQueryServices.Characters;

internal sealed class CharacterService : ICharacterService
{
    private readonly IQueryCharacterService queryCharacterService;

    public CharacterService(IQueryCharacterService queryCharacterService)
    {
        this.queryCharacterService = queryCharacterService;
    }
    
    public int GetDp(GameCharacterId characterId)
    {
        var character = queryCharacterService.GetCharacter(characterId);
        return queryCharacterService.GetDp(character);
    }
}