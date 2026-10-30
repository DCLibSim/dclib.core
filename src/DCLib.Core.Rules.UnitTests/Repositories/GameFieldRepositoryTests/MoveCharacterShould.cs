namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class MoveCharacterShould
{
    [Fact]
    public void MoveCharacterFromBreedingToBattle()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var characterId = new GameCharacterId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCharacter(player, characterId, Location.BreedingArea);

        repo.MoveCharacter(characterId, Location.BattleArea);

        Assert.Equal(Location.BattleArea, repo.GetCharacterLocation(characterId));
    }

    [Fact]
    public void Throw_WhenCharacterMissing()
    {
        var repo = new GameFieldRepository();

        Assert.Throws<InvalidGameStateException>(() =>
            repo.MoveCharacter(new GameCharacterId(), Location.BattleArea));
    }
}