namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class RemoveDigivolutionCardShould
{
    [Fact]
    public void RemoveSpecificCardAndMap()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());
        var card = new GameCardId();
        var card2 = new GameCardId();

        repo.AddTopCard(character.CharacterIdentifier, card);
        repo.AddTopCard(character.CharacterIdentifier, card2);

        Assert.True(repo.RemoveDigivolutionCard(character.CharacterIdentifier, card));
        Assert.Null(repo.GetCharacterFromCard(card));
    }
}