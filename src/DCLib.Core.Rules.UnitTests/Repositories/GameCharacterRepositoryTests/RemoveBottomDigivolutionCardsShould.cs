namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class RemoveBottomDigivolutionCardsShould
{
    [Fact]
    public void RemoveFromBottomAndUpdateMap()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        var d1 = new GameCardId();
        repo.AddTopCard(character.Id, d1);

        var removed = repo.RemoveBottomDigivolutionCards(character.Id, 1)!;

        Assert.Single(removed);
        Assert.Null(repo.GetCharacterFromCard(removed[0]));
    }
}