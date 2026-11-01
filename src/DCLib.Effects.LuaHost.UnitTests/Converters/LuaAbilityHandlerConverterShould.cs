namespace DCLib.Effects.LuaHost.UnitTests.Converters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;

public class LuaAbilityHandlerConverterShould
{
    [Fact]
    public void ConvertAbilityHandlerToLuaAndBack()
    {
        using var state = Lua54State.Create();
        var handlerConverter = new LuaAbilityHandlerConverter();
        var context = new LuaConversionContext(
            state,
            new ServiceCollection().BuildServiceProvider(),
            new LuaFunctionInvoker(),
            state.CreateTable());
        AbilityHandler expected = new Player(1);

        var luaValue = handlerConverter.ConvertToSource(expected, context);
        var actual = handlerConverter.ConvertToTarget(luaValue, context);

        Assert.Equal(expected, actual);
        Assert.Equal(1, luaValue.Read<LuaTable>()["player"].Read<double>());
    }
}
