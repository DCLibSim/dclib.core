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
        repo.AddTopCard(character.CharacterIdentifier, digivolve);
        repo.AddLinkedCard(character.CharacterIdentifier, linked);

        Assert.True(repo.Remove(character.CharacterIdentifier));
        Assert.Null(repo.Get(character.CharacterIdentifier));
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