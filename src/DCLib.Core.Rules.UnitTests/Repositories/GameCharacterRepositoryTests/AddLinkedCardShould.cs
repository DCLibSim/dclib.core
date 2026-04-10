namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class AddLinkedCardShould
{
    [Fact]
    public void AddLinkedCardAndRegisterMap()
    {
        var repo = new GameCharacterRepository();
        var top = new GameCardId();
        var linked = new GameCardId();

        var character = repo.Create(top);

        var result = repo.AddLinkedCard(character.CharacterIdentifier, linked);

        Assert.True(result);
        Assert.Contains(linked, character.LinkedCards);
        Assert.Equal(character, repo.GetCharacterFromCard(linked));
    }

    [Fact]
    public void FailWhenMaximumExceeded()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        character.MaximumLinkedCards = 0;

        Assert.False(repo.AddLinkedCard(character.CharacterIdentifier, new GameCardId()));
    }

    [Fact]
    public void FailWhenInstanceMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.False(repo.AddLinkedCard(new GameCharacterId(), new GameCardId()));
    }
}