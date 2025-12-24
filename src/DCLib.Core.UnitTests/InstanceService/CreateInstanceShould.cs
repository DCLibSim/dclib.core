namespace DCLib.Core.UnitTests.InstanceService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.InstanceService;
using DefaultService;
using Xunit;

public class CreateInstanceShould
{
    [Fact]
    public void CreateInstance_ShouldReturnNull_WhenLocationIsInvalid()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card);
        var instanceService = new InstanceService();

        // Act
        var result = instanceService.CreateInstance(player, Location.Trash, card, field);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void CreateInstance_ShouldReturnNull_WhenBreedingAreaIsOccupied()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card1 = DefaultInstances.DefaultGameCard();
        var card2 = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card1, card2);
        var instanceService = new InstanceService();

        // Act
        instanceService.CreateInstance(player, Location.BreedingArea, card1, field);
        var result = instanceService.CreateInstance(player, Location.BreedingArea, card2, field);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void CreateInstance_ShouldAddInstance_ToBattleArea()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card);
        var instanceService = new InstanceService();

        // Act
        var instance = instanceService.CreateInstance(player, Location.BattleArea, card, field);

        // Assert
        Assert.NotNull(instance);
        Assert.Equal(player, instance.Controller);
        Assert.Equal(Location.BattleArea, instance.Location);
        Assert.Contains(field.BattleArea, fId => fId == instance.FieldIdentifier);
    }

    [Fact]
    public void CreateInstance_ShouldSetBreedingArea()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card);
        var instanceService = new InstanceService();

        // Act
        var instance = instanceService.CreateInstance(player, Location.BreedingArea, card, field);

        // Assert
        Assert.NotNull(instance);
        Assert.Equal(player, instance.Controller);
        Assert.Equal(Location.BreedingArea, instance.Location);
        Assert.Equal(field.BreedingArea, instance.FieldIdentifier);
    }
}