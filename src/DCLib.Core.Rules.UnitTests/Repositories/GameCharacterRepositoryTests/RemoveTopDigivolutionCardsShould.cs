namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class RemoveTopDigivolutionCardsShould
{
    [Fact]
    public void RemoveCardsAndUpdateMap()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        var d1 = new GameCardId();
        var d2 = new GameCardId();

        repo.AddTopCard(character.Id, d1);
        repo.AddTopCard(character.Id, d2);

        var removed = repo.RemoveTopDigivolutionCards(character.Id, 1)!;

        Assert.Single(removed);
        Assert.Null(repo.GetCharacterFromCard(removed[0]));
    }

    [Fact]
    public void ReturnNullWhenInstanceMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.Null(repo.RemoveTopDigivolutionCards(new GameCharacterId(), 1));
    }
}