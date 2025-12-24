namespace DCLib.Core.UnitTests.InstanceService;

using Data.Types;
using DefaultService;
using Game.Models;
using Services.InstanceService;

public class DeleteInstanceShould
{
    [Fact]
    public void DeleteInstance_ShouldRemoveInstance_WhenExists()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card);
        var instanceService = new InstanceService();
        var instance = instanceService.CreateInstance(player, Location.BattleArea, card, field)!;

        // Act
        var result = instanceService.DeleteInstance(instance.FieldIdentifier, Location.Trash);

        // Assert
        Assert.True(result);
        Assert.Null(instanceService.GetInstance(instance.FieldIdentifier));
        Assert.DoesNotContain(field.BattleArea, fId => fId == instance.FieldIdentifier);
    }

    [Fact]
    public void DeleteInstance_ShouldReturnFalse_WhenInstanceDoesNotExist()
    {
        // Arrange
        var instanceService = new InstanceService();
        
        // Act
        var result = instanceService.DeleteInstance(new GameInstanceId(), Location.Trash);

        // Assert
        Assert.False(result);
    }
}