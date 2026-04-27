namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class RemoveLinkedCardShould
{
    [Fact]
    public void RemoveLinkedCardAndMap()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());
        var linked = new GameCardId();

        repo.AddLinkedCard(character.CharacterIdentifier, linked);

        Assert.True(repo.RemoveLinkedCard(character.CharacterIdentifier, linked));
        Assert.Null(repo.GetCharacterFromCard(linked));
    }
}