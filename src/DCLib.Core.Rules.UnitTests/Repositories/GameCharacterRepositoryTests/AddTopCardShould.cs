namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class AddTopCardShould
{
    [Fact]
    public void AddTopCardAndUpdateMaps()
    {
        var repo = new GameCharacterRepository();
        var top = new GameCardId();
        var newTop = new GameCardId();

        var character = repo.Create(top);

        var result = repo.AddTopCard(character.CharacterIdentifier, newTop);

        Assert.True(result);
        Assert.Equal(newTop, character.TopCard);
        Assert.Contains(top, character.DigivolutionCards);
        Assert.Equal(character, repo.GetCharacterFromCard(newTop));
        Assert.Equal(character, repo.GetCharacterFromCard(top));
    }

    [Fact]
    public void ReturnFalseWhenInstanceMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.False(repo.AddTopCard(new GameCharacterId(), new GameCardId()));
    }
}