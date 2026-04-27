namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class GetCharacterFromCardShould
{
    [Fact]
    public void ReturnCharacterWhenMapped()
    {
        var repo = new GameCharacterRepository();
        var top = new GameCardId();

        var character = repo.Create(top);

        Assert.Equal(character, repo.GetCharacterFromCard(top));
    }

    [Fact]
    public void ReturnNullWhenUnmapped()
    {
        var repo = new GameCharacterRepository();

        Assert.Null(repo.GetCharacterFromCard(new GameCardId()));
    }
}