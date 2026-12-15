namespace DCLib.Effects.LuaHost.UnitTests.BT9_XAntibodyShould;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using Xunit;

public class LuaOperationFuncConverterShould
{
    [Fact]
    public async Task ConvertLuaOperation_AndAwaitItsResult()
    {
        var setup = LuaPuzzleMockCreator.Create();
        await setup.LuaScriptRuntime.InitialiseAsync(
            """
            operation_called = false
            function test_operation(ability, player, cards, characters, targetPlayer, reasonAbility, reason, reasonPlayer)
                operation_called = true
                return 7
            end
            """,
            new Dictionary<string, string>());

        var luaState = setup.ServiceProvider.GetRequiredService<ILuaState>();
        var converter = setup.ServiceProvider.GetRequiredService<ILuaConverter<OperationFunc>>();
        var operation = converter.ConvertToEngine(luaState["test_operation"]);
        var result = await operation(new AbilityId(), new Player(0), [], [], null, null, Reason.None, null);

        Assert.Equal(7, result);
        Assert.True(luaState["operation_called"].Read<bool>());
    }
}
