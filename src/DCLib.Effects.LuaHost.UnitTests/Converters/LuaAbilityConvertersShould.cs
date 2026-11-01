namespace DCLib.Effects.LuaHost.UnitTests.Converters;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Effects.LuaHost.Converters;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;

public class LuaAbilityConvertersShould
{
    [Fact]
    public void ConvertLuaNumberToConstantAbilityValueAndBack()
    {
        using var state = Lua54State.Create();
        var converter = new LuaAbilityConverters();
        var context = CreateContext(state);
        var converted = converter.ConvertToTarget((LuaValue)5, context);
        var roundTripped = converter.ConvertToSource(converted, context);

        var valueFunc = converted ?? throw new InvalidOperationException("The numeric value was not converted.");
        Assert.Equal(5, valueFunc(default, null, null, null, null, default));
        Assert.Equal(5, roundTripped.Read<double>());
    }

    [Fact]
    public void ConvertLuaFunctionToAbilityValue()
    {
        using var state = Lua54State.Create();
        state.DoString("function TestValue(self, card, character, player, ability, reason) return 17 end");
        var converter = new LuaAbilityConverters();
        var context = CreateContext(state);
        var functionValue = state["TestValue"];
        var function = functionValue.Read<LuaFunction>();

        var converted = converter.ConvertToTarget(functionValue, context);
        var valueFunc = converted ?? throw new InvalidOperationException("The function value was not converted.");
        var result = valueFunc(default, null, null, null, null, default);
        var roundTripped = converter.ConvertToSource(converted, context);

        Assert.Equal(17, result);
        Assert.Equal(function, roundTripped);
    }

    private static LuaConversionContext CreateContext(Lua54State state) =>
        new(state, new ServiceCollection().BuildServiceProvider(), new LuaFunctionInvoker(), state.CreateTable());
}
