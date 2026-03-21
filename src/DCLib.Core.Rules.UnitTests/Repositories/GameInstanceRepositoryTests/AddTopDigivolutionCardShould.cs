namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class AddTopDigivolutionCardShould
{
    [Fact]
    public void ReturnFalseWhenInstanceDoesNotExist()
    {
        var repository = new GameInstanceRepository();
        var instanceId = new GameInstanceId();
        var cardId = new GameCardId();

        var result = repository.AddTopDigivolutionCard(instanceId, cardId);

        Assert.False(result);
        Assert.Null(repository.GetInstanceFromCard(cardId));
    }

    [Fact]
    public void AddCardToTopOfDigivolutionStack()
    {
        var repository = new GameInstanceRepository();
        var topCard = new GameCardId();
        var instance = repository.Create(topCard);

        var cardId = new GameCardId();

        var result = repository.AddTopDigivolutionCard(instance.FieldIdentifier, cardId);

        Assert.True(result);
        Assert.Equal(cardId, instance.DigivolutionCards[0]);
    }

    [Fact]
    public void PushExistingCardsDownWhenAddingToTop()
    {
        var repository = new GameInstanceRepository();
        var topCard = new GameCardId();
        var instance = repository.Create(topCard);

        var first = new GameCardId();
        var second = new GameCardId();

        repository.AddTopDigivolutionCard(instance.FieldIdentifier, first);
        repository.AddTopDigivolutionCard(instance.FieldIdentifier, second);

        Assert.Equal(new[] { second, first }, instance.DigivolutionCards);
    }

    [Fact]
    public void RegisterCardInInstanceMap()
    {
        var repository = new GameInstanceRepository();
        var topCard = new GameCardId();
        var instance = repository.Create(topCard);

        var cardId = new GameCardId();

        repository.AddTopDigivolutionCard(instance.FieldIdentifier, cardId);

        var resolvedInstance = repository.GetInstanceFromCard(cardId);

        Assert.NotNull(resolvedInstance);
        Assert.Equal(instance.FieldIdentifier, resolvedInstance!.FieldIdentifier);
    }
}