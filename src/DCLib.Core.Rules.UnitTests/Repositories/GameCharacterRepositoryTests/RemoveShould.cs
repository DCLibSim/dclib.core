namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class RemoveShould
{
    [Fact]
    public void RemoveInstanceAndAllCardsFromMap()
    {
        var repo = new GameCharacterRepository();
        var top = new GameCardId();
        var digivolve = new GameCardId();
        var linked = new GameCardId();

        var character = repo.Create(top);
        repo.AddTopCard(character.Id, digivolve);
        repo.AddLinkedCard(character.Id, linked);

        Assert.True(repo.Remove(character.Id));
        Assert.Null(repo.Get(character.Id));
        Assert.Null(repo.GetCharacterFromCard(top));
        Assert.Null(repo.GetCharacterFromCard(digivolve));
        Assert.Null(repo.GetCharacterFromCard(linked));
    }

    [Fact]
    public void ReturnFalseWhenMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.False(repo.Remove(new GameCharacterId()));
    }
}