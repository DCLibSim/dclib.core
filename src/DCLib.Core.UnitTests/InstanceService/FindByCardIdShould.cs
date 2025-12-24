namespace DCLib.Core.UnitTests.InstanceService;

using Data.Types;
using DefaultService;
using Game.Models;
using Services.InstanceService;

public class FindByCardIdShould
{
    [Fact]
    public void FindByCard_ShouldReturnInstance_WhenCardExists()
    {
        // Arrange
        var player = DefaultInstances.DefaultPlayer;
        var card = DefaultInstances.DefaultGameCard();
        var field = DefaultInstances.DefaultField(card);
        var instanceService = new InstanceService();
        var instance = instanceService.CreateInstance(player, Location.BattleArea, card, field)!;

        // Act
        var found = instanceService.FindByCard(card.FieldId);

        // Assert
        Assert.Equal(instance, found);
    }

    [Fact]
    public void FindByCard_ShouldReturnNull_WhenCardDoesNotExist()
    {
        // Arrange
        var instanceService = new InstanceService();
        
        // Act
        var found = instanceService.FindByCard(new GameCardId());

        // Assert
        Assert.Null(found);
    }
}