namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class AddBottomDigivolutionCardShould
{
    [Fact]
    public void ReturnFalseWhenCharacterDoesNotExist()
    {
        var repository = new GameCharacterRepository();
        var characterId = new GameCharacterId();
        var cardId = new GameCardId();

        var result = repository.AddBottomDigivolutionCard(characterId, cardId);

        Assert.False(result);
        Assert.Null(repository.GetCharacterFromCard(cardId));
    }

    [Fact]
    public void AddCardToBottomOfDigivolutionStack()
    {
        var repository = new GameCharacterRepository();
        var topCard = new GameCardId();
        var character = repository.Create(topCard);

        var cardId = new GameCardId();

        var result = repository.AddBottomDigivolutionCard(character.CharacterIdentifier, cardId);

        Assert.True(result);
        Assert.Equal(cardId, character.DigivolutionCards[^1]);
    }

    [Fact]
    public void PreserveExistingDigivolutionOrderWhenAddingToBottom()
    {
        var repository = new GameCharacterRepository();
        var topCard = new GameCardId();
        var character = repository.Create(topCard);

        var first = new GameCardId();
        var second = new GameCardId();
        var bottom = new GameCardId();

        repository.AddTopDigivolutionCard(character.CharacterIdentifier, first);
        repository.AddTopDigivolutionCard(character.CharacterIdentifier, second);

        repository.AddBottomDigivolutionCard(character.CharacterIdentifier, bottom);

        Assert.Equal(new[] { second, first, bottom }, character.DigivolutionCards);
    }

    [Fact]
    public void RegisterCardInInstanceMap()
    {
        var repository = new GameCharacterRepository();
        var topCard = new GameCardId();
        var character = repository.Create(topCard);

        var cardId = new GameCardId();

        repository.AddBottomDigivolutionCard(character.CharacterIdentifier, cardId);

        var resolvedInstance = repository.GetCharacterFromCard(cardId);

        Assert.NotNull(resolvedInstance);
        Assert.Equal(character.CharacterIdentifier, resolvedInstance!.CharacterIdentifier);
    }
}