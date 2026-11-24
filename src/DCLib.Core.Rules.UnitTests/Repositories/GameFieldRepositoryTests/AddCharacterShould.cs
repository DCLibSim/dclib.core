namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class AddCharacterShould
{
    [Fact]
    public void AddCharacterToBreedingArea()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var characterId = new GameCharacterId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCharacter(player, characterId, Location.BreedingArea);

        Assert.Equal(Location.BreedingArea, repo.GetCharacterLocation(characterId));
        Assert.Equal(player, repo.GetCharacterController(characterId));
    }

    [Fact]
    public void Throw_WhenBreedingAreaOccupied()
    {
        var repo = new GameFieldRepository();
        var player = new Player();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCharacter(player, new GameCharacterId(), Location.BreedingArea);

        Assert.Throws<InvalidGameOperationException>(() =>
            repo.AddCharacter(player, new GameCharacterId(), Location.BreedingArea));
    }

    [Fact]
    public void Throw_WhenInvalidLocation()
    {
        var repo = new GameFieldRepository();
        var player = new Player();

        repo.AddPlayerField(player, Array.Empty<GameCard>());

        Assert.Throws<InvalidGameOperationException>(() =>
            repo.AddCharacter(player, new GameCharacterId(), Location.Hand));
    }
}