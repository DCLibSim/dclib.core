namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class GetValuesShould
{
    [Fact]
    public void ReturnOnlyExistingInstances()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        var result = repo.GetValues(character.CharacterIdentifier, new GameCharacterId());

        Assert.Single(result);
    }
}