namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;

public sealed class SetSuspendedShould
{
    [Fact]
    public void UpdateSuspendedState()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        Assert.True(repo.SetSuspended(character.CharacterIdentifier, Position.Suspended));
        Assert.Equal(Position.Suspended, character.Suspended);
    }

    [Fact]
    public void ReturnFalseWhenNoChange()
    {
        var repo = new GameCharacterRepository();
        var character = repo.Create(new GameCardId());

        Assert.False(repo.SetSuspended(character.CharacterIdentifier, Position.Unsuspended));
    }

    [Fact]
    public void ReturnFalseWhenInstanceMissing()
    {
        var repo = new GameCharacterRepository();

        Assert.False(repo.SetSuspended(new GameCharacterId(), Position.Suspended));
    }
}