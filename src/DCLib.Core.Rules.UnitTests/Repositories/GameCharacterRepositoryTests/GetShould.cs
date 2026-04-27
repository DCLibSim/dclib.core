namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class GetShould
{
    [Fact]
    public void ReturnCharacterWhenExists()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        Assert.Equal(character, repo.Get(character.CharacterIdentifier));
    }

    [Fact]
    public void ReturnNullWhenMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.Null(repo.Get(new GameCharacterId()));
    }
}