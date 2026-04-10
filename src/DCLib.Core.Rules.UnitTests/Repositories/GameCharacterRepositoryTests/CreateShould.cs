namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class CreateShould
{
    [Fact]
    public void CreateCharacterAndRegisterTopCard()
    {
        var repo = new GameCharacterRepository();
        var topCard = new GameCardId();

        var character = repo.Create(topCard);

        Assert.NotNull(repo.Get(character.CharacterIdentifier));
        Assert.Equal(topCard, character.TopCard);
        Assert.Equal(character, repo.GetCharacterFromCard(topCard));
    }
}