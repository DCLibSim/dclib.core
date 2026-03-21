namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class AddBottomDigivolutionCardShould
{
    [Fact]
    public void ReturnFalseWhenInstanceDoesNotExist()
    {
        var repository = new GameInstanceRepository();
        var instanceId = new GameInstanceId();
        var cardId = new GameCardId();

        var result = repository.AddBottomDigivolutionCard(instanceId, cardId);

        Assert.False(result);
        Assert.Null(repository.GetInstanceFromCard(cardId));
    }

    [Fact]
    public void AddCardToBottomOfDigivolutionStack()
    {
        var repository = new GameInstanceRepository();
        var topCard = new GameCardId();
        var instance = repository.Create(topCard);

        var cardId = new GameCardId();

        var result = repository.AddBottomDigivolutionCard(instance.FieldIdentifier, cardId);

        Assert.True(result);
        Assert.Equal(cardId, instance.DigivolutionCards[^1]);
    }

    [Fact]
    public void PreserveExistingDigivolutionOrderWhenAddingToBottom()
    {
        var repository = new GameInstanceRepository();
        var topCard = new GameCardId();
        var instance = repository.Create(topCard);

        var first = new GameCardId();
        var second = new GameCardId();
        var bottom = new GameCardId();

        repository.AddTopDigivolutionCard(instance.FieldIdentifier, first);
        repository.AddTopDigivolutionCard(instance.FieldIdentifier, second);

        repository.AddBottomDigivolutionCard(instance.FieldIdentifier, bottom);

        Assert.Equal(new[] { second, first, bottom }, instance.DigivolutionCards);
    }

    [Fact]
    public void RegisterCardInInstanceMap()
    {
        var repository = new GameInstanceRepository();
        var topCard = new GameCardId();
        var instance = repository.Create(topCard);

        var cardId = new GameCardId();

        repository.AddBottomDigivolutionCard(instance.FieldIdentifier, cardId);

        var resolvedInstance = repository.GetInstanceFromCard(cardId);

        Assert.NotNull(resolvedInstance);
        Assert.Equal(instance.FieldIdentifier, resolvedInstance!.FieldIdentifier);
    }
}