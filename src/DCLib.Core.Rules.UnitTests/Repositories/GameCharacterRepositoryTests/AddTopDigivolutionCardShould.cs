namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class AddTopDigivolutionCardShould
{
    [Fact]
    public void ReturnFalseWhenCharacterDoesNotExist()
    {
        var repository = new GameCharacterRepository();
        var characterId = new GameCharacterId();
        var cardId = new GameCardId();

        var result = repository.AddTopDigivolutionCard(characterId, cardId);

        Assert.False(result);
        Assert.Null(repository.GetCharacterFromCard(cardId));
    }

    [Fact]
    public void AddCardToTopOfDigivolutionStack()
    {
        var repository = new GameCharacterRepository();
        var topCard = new GameCardId();
        var character = repository.Create(topCard);

        var cardId = new GameCardId();

        var result = repository.AddTopDigivolutionCard(character.CharacterIdentifier, cardId);

        Assert.True(result);
        Assert.Equal(cardId, character.DigivolutionCards[0]);
    }

    [Fact]
    public void PushExistingCardsDownWhenAddingToTop()
    {
        var repository = new GameCharacterRepository();
        var topCard = new GameCardId();
        var character = repository.Create(topCard);

        var first = new GameCardId();
        var second = new GameCardId();

        repository.AddTopDigivolutionCard(character.CharacterIdentifier, first);
        repository.AddTopDigivolutionCard(character.CharacterIdentifier, second);

        Assert.Equal(new[] { second, first }, character.DigivolutionCards);
    }

    [Fact]
    public void RegisterCardInInstanceMap()
    {
        var repository = new GameCharacterRepository();
        var topCard = new GameCardId();
        var character = repository.Create(topCard);

        var cardId = new GameCardId();

        repository.AddTopDigivolutionCard(character.CharacterIdentifier, cardId);

        var resolvedInstance = repository.GetCharacterFromCard(cardId);

        Assert.NotNull(resolvedInstance);
        Assert.Equal(character.CharacterIdentifier, resolvedInstance!.CharacterIdentifier);
    }
}