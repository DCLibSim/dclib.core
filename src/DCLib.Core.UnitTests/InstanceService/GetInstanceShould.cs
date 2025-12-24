namespace DCLib.Core.UnitTests.InstanceService;

using Data.Types;
using DefaultService;
using Game.Models;
using Services.InstanceService;

public class GetInstanceShould
{
    [Fact]
    public void GetInstance_ShouldReturnInstance_WhenExists()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card);
        var instanceService = new InstanceService();
        var instance = instanceService.CreateInstance(player, Location.BattleArea, card, field)!;

        // Act
        var retrieved = instanceService.GetInstance(instance.FieldIdentifier);

        // Assert
        Assert.Equal(instance, retrieved);
    }

    [Fact]
    public void GetInstance_ShouldReturnNull_WhenInstanceDoesNotExist()
    {
        // Arrange
        var instanceService = new InstanceService();
        
        // Act
        var retrieved = instanceService.GetInstance(new GameInstanceId());

        // Assert
        Assert.Null(retrieved);
    }
}