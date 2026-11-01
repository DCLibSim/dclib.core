namespace DCLib.Effects.LuaHost.UnitTests.IdMetatableShould;

using Converters.TypeConverters;
using Converters.TypeConverters.LuaUserData;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;
using ServiceCollectionExtensions;

public class LuaIdMethodDispatchShould
{
    [Fact]
    public async Task DispatchMethodsByIdKindAndPreserveRoundTripReads()
    {
        var stateAccessor = new LuaStateAccessor();
        var services = new ServiceCollection();
        services.AddSingleton(stateAccessor);
        services.AddDcLibLuaHost();
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var stateBuilder = new LuaStateBuilder<Lua54State>(scope.ServiceProvider, () =>
        {
            var state = Lua54State.Create();
            stateAccessor.State = state;
            return state;
        });
        stateBuilder.AddScript("""
            Ability = { Kind = function(self) return "ability" end }
            Card = { Kind = function(self) return "card" end }
            Character = { IsColour = function(self, colour) return colour == 7 end }
            """);
        stateBuilder.AddInitializer(_ => scope.ServiceProvider.GetRequiredService<LuaIdFactory>().Initialize());
        using var state = await stateBuilder.BuildAsync();

        var characterId = new GameCharacterId(Guid.NewGuid());
        var cardId = new GameCardId(Guid.NewGuid());
        var abilityId = new AbilityId(Guid.NewGuid());
        var characterConverter = scope.ServiceProvider.GetRequiredService<ILuaConverter<GameCharacterId>>();
        var cardConverter = scope.ServiceProvider.GetRequiredService<ILuaConverter<GameCardId>>();
        var abilityConverter = scope.ServiceProvider.GetRequiredService<ILuaConverter<AbilityId>>();

        var character = characterConverter.ConvertToScript(characterId);
        var card = cardConverter.ConvertToScript(cardId);
        var ability = abilityConverter.ConvertToScript(abilityId);

        Assert.Equal(characterId, characterConverter.ConvertToEngine(character));
        Assert.Equal(cardId, cardConverter.ConvertToEngine(card));
        Assert.Equal(abilityId, abilityConverter.ConvertToEngine(ability));

        state["target"] = character;
        state["card"] = card;
        state["ability"] = ability;
        var results = state.DoString("""
            return target:IsColour(7), card:Kind(), ability:Kind()
            """);

        Assert.True(results[0].Read<bool>());
        Assert.Equal("card", results[1].Read<string>());
        Assert.Equal("ability", results[2].Read<string>());
        Assert.Throws<LuaException>(() => state.DoString("return card:IsColour(7)"));
    }
}
