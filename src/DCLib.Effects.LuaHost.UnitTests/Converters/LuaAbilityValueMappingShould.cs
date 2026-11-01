namespace DCLib.Effects.LuaHost.UnitTests.Converters;

using Ability;
using Builder;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Effects.LuaHost;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;
using NSubstitute;

public class LuaAbilityValueMappingShould
{
    [Fact]
    public void MapFunctionValueFromLuaAbilityRegistration()
    {
        using var state = Lua54State.Create();
        state.OpenLibraries();
        var abilityService = Substitute.For<IAbilityService>();
        var serviceProvider = new ServiceCollection()
            .AddSingleton(abilityService)
            .AddLuaHostConverters()
            .BuildServiceProvider();
        var invoker = new LuaFunctionInvoker();
        new LuaTableBuilder("Ability", state, serviceProvider)
            .MapAbilityFunctions(invoker, state, serviceProvider, state.CreateTable());

        ValueFunc? registeredValue = null;
        abilityService
            .When(service => service.SetValue(Arg.Any<AbilityId>(), Arg.Any<ValueFunc>()))
            .Do(call => registeredValue = call.ArgAt<ValueFunc>(1));

        var cardId = Guid.NewGuid();
        state.DoString($$"""
            Ability.Register({
                type = 1,
                source = { card = '{{cardId}}' },
                handler = { card = '{{cardId}}' },
                value = function(self, card, character, player, ability, reason)
                    return 17
                end
            })
            """);

        var valueFunc = registeredValue
            ?? throw new InvalidOperationException("The ability value was not registered.");
        Assert.Equal(17, valueFunc(default, null, null, null, null, default));
    }
}
