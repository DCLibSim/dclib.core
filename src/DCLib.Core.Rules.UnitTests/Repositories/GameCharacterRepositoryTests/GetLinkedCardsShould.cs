namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class GetLinkedCardsShould
{
    [Fact]
    public void ReturnLinkedCards()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());
        var linked = new GameCardId();

        repo.AddLinkedCard(character.CharacterIdentifier, linked);

        Assert.Contains(linked, repo.GetLinkedCards(character.CharacterIdentifier)!);
    }

    [Fact]
    public void ReturnNullWhenInstanceMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.Null(repo.GetLinkedCards(new GameCharacterId()));
    }
}