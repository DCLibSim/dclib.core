namespace DCLib.Effects.LuaHost.UnitTests.Converters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Converters;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;
using NuLua.Lua54;
using Microsoft.Extensions.DependencyInjection;

public class LuaAbilityIdConverterShould
{
    [Fact]
    public void ReadAbilityIdFromGuidString()
    {
        var expected = new AbilityId(Guid.NewGuid());
        var converter = new LuaAbilityIdConverter();
        using var state = Lua54State.Create();
        var context = new LuaConversionContext(state, new ServiceCollection().BuildServiceProvider(),
            new LuaFunctionInvoker(), state.CreateTable());
        var converted = converter.ConvertToTarget(expected.ToString(), context);
        var actual = converter.ConvertToSource(converted, context);

        Assert.Equal(expected, converted);
        Assert.Equal(expected.ToString(), actual.Read<string>());
    }

    [Fact]
    public void RejectNonStringAbilityId()
    {
        using var state = Lua54State.Create();
        using var services = new ServiceCollection().BuildServiceProvider();
        var context = new LuaConversionContext(state, services, new LuaFunctionInvoker(), state.CreateTable());

        Assert.Throws<InvalidLuaDataTypeException<AbilityId>>(
            () => new LuaAbilityIdConverter().ConvertToTarget(LuaValue.Nil,
                context));
    }
}
