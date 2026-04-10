namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class RemoveCharacterShould
{
    [Fact]
    public void RemoveCharacterFromBattleArea()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var characterId = new GameCharacterId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCharacter(player, characterId, Location.BattleArea);

        repo.RemoveCharacter(characterId);

        Assert.Equal(Location.Unknown, repo.GetCharacterLocation(characterId));
        Assert.Null(repo.GetCharacterController(characterId));
    }

    [Fact]
    public void NotThrow_WhenCharacterMissing()
    {
        var repo = new GameFieldRepository();

        repo.RemoveCharacter(new GameCharacterId());
    }
}