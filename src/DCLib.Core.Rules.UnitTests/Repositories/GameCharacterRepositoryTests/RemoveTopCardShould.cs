namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class RemoveTopCardShould
{
    [Fact]
    public void RemoveTopAndPromoteDigivolutionCard()
    {
        var repo = new GameCharacterRepository();
        var top = new GameCardId();
        var next = new GameCardId();

        var character = repo.Create(top);
        repo.AddTopCard(character.CharacterIdentifier, next);

        var removed = repo.RemoveTopCard(character.CharacterIdentifier);

        Assert.Equal(next, removed);
        Assert.Equal(top, character.TopCard);
        Assert.Null(repo.GetCharacterFromCard(next));
        Assert.Equal(character, repo.GetCharacterFromCard(top));
    }

    [Fact]
    public void ReturnNullWhenNoDigivolutionCards()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        Assert.Null(repo.RemoveTopCard(character.CharacterIdentifier));
    }
}