namespace DCLib.Core.UnitTests.Repositories.GameStateRepositoryTests;

using DCLib.Core.Data.Types;
using DCLib.Core.Repositories.GameStateRepository;
using Xunit;

public sealed class AddMemoryShould
{
    [Fact]
    public void IncreaseMemoryForPlayerZero()
    {
        var repository = new GameStateRepository();

        repository.AddMemory(new Player(0), 3);

        Assert.Equal(3, repository.GetMemory(new Player(0)));
        Assert.Equal(-3, repository.GetMemory(new Player(1)));
    }

    [Fact]
    public void DecreaseMemoryForPlayerOne()
    {
        var repository = new GameStateRepository();

        repository.AddMemory(new Player(1), 2);

        Assert.Equal(2, repository.GetMemory(new Player(1)));
        Assert.Equal(-2, repository.GetMemory(new Player(0)));
    }

    [Fact]
    public void ClampMemoryToPositiveTen()
    {
        var repository = new GameStateRepository();

        repository.AddMemory(new Player(0), 50);

        Assert.Equal(10, repository.GetMemory(new Player(0)));
    }

    [Fact]
    public void ClampMemoryToNegativeTen()
    {
        var repository = new GameStateRepository();

        repository.AddMemory(new Player(1), 50);

        Assert.Equal(10, repository.GetMemory(new Player(1)));
    }

    [Fact]
    public void AccumulateMemoryWithMultipleUpdates()
    {
        var repository = new GameStateRepository();

        repository.AddMemory(new Player(0), 3);
        repository.AddMemory(new Player(0), 2);

        Assert.Equal(5, repository.GetMemory(new Player(0)));
    }
}