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
}
