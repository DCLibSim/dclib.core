namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

/// <summary>
/// A card has one owning character. A character that is only being played may hold a card another character still owns,
/// without taking ownership, until that character lets go of it.
/// </summary>
public sealed class SharedCardsShould
{
    [Fact]
    public void RejectACardThatAnotherCharacterOwns()
    {
        var repo = new GameCharacterRepository();
        var owner = repo.Create(new GameCardId());
        var card = new GameCardId();
        repo.AddBottomDigivolutionCard(owner.CharacterIdentifier, card);
        var other = repo.Create(new GameCardId());

        Assert.Throws<ArgumentException>(() => repo.AddBottomDigivolutionCard(other.CharacterIdentifier, card));
    }

    [Fact]
    public void HoldASharedCardWithoutTakingOwnership()
    {
        var repo = new GameCharacterRepository();
        var owner = repo.Create(new GameCardId());
        var card = new GameCardId();
        repo.AddBottomDigivolutionCard(owner.CharacterIdentifier, card);
        var other = repo.Create(new GameCardId());

        Assert.True(repo.AddBottomDigivolutionCard(other.CharacterIdentifier, card, allowSharedCard: true));

        Assert.Contains(card, other.DigivolutionCards);
        Assert.Contains(card, owner.DigivolutionCards);
        Assert.Equal(owner, repo.GetCharacterFromCard(card));
    }

    [Fact]
    public void TakeOwnershipOfASharedCardOnceTheOwnerLetsGo()
    {
        var repo = new GameCharacterRepository();
        var owner = repo.Create(new GameCardId());
        var card = new GameCardId();
        repo.AddBottomDigivolutionCard(owner.CharacterIdentifier, card);
        var other = repo.Create(new GameCardId());
        repo.AddBottomDigivolutionCard(other.CharacterIdentifier, card, allowSharedCard: true);

        repo.RemoveDigivolutionCard(owner.CharacterIdentifier, card);
        repo.AddBottomDigivolutionCard(other.CharacterIdentifier, card);

        Assert.Equal(other, repo.GetCharacterFromCard(card));
        Assert.Single(other.DigivolutionCards, card);
    }

    [Fact]
    public void NotHoldTheSameCardTwice()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());
        var card = new GameCardId();

        repo.AddBottomDigivolutionCard(character.CharacterIdentifier, card);
        repo.AddBottomDigivolutionCard(character.CharacterIdentifier, card);

        Assert.Single(character.DigivolutionCards, card);
    }

    [Fact]
    public void LeaveASharedCardWithItsOwnerWhenTheOtherCharacterIsRemoved()
    {
        var repo = new GameCharacterRepository();
        var owner = repo.Create(new GameCardId());
        var card = new GameCardId();
        repo.AddBottomDigivolutionCard(owner.CharacterIdentifier, card);
        var other = repo.Create(new GameCardId());
        repo.AddBottomDigivolutionCard(other.CharacterIdentifier, card, allowSharedCard: true);

        repo.Remove(other.CharacterIdentifier);

        Assert.Equal(owner, repo.GetCharacterFromCard(card));
    }

    [Fact]
    public void NotInsertTheTopCardIntoTheStackWhenItIsAlreadyTheTopCard()
    {
        var repo = new GameCharacterRepository();
        var top = new GameCardId();
        var character = repo.Create(top);

        Assert.True(repo.AddTopCard(character.CharacterIdentifier, top));

        Assert.Equal(top, character.TopCard);
        Assert.Empty(character.DigivolutionCards);
    }

    [Fact]
    public void NotLinkTheSameCardTwice()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());
        var card = new GameCardId();

        repo.AddLinkedCard(character.CharacterIdentifier, card);
        repo.AddLinkedCard(character.CharacterIdentifier, card);

        Assert.Single(character.LinkedCards, card);
    }

    [Fact]
    public void HoldASharedLinkWithoutTakingOwnership()
    {
        var repo = new GameCharacterRepository();
        var owner = repo.Create(new GameCardId());
        var card = new GameCardId();
        repo.AddLinkedCard(owner.CharacterIdentifier, card);
        var other = repo.Create(new GameCardId());

        Assert.Throws<ArgumentException>(() => repo.AddLinkedCard(other.CharacterIdentifier, card));
        Assert.True(repo.AddLinkedCard(other.CharacterIdentifier, card, allowSharedCard: true));

        Assert.Contains(card, other.LinkedCards);
        Assert.Equal(owner, repo.GetCharacterFromCard(card));
    }

    [Fact]
    public void HoldASharedTopCardWithoutTakingOwnership()
    {
        var repo = new GameCharacterRepository();
        var owner = repo.Create(new GameCardId());
        var card = new GameCardId();
        repo.AddBottomDigivolutionCard(owner.CharacterIdentifier, card);
        var other = repo.Create(new GameCardId());
        var previousTop = other.TopCard;

        Assert.True(repo.AddTopCard(other.CharacterIdentifier, card, allowSharedCard: true));

        Assert.Equal(card, other.TopCard);
        Assert.Equal(new[] { previousTop }, other.DigivolutionCards);
        Assert.Equal(owner, repo.GetCharacterFromCard(card));
    }
}
