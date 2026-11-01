namespace DCLib.Effects.LuaHost.UnitTests;

using Ability;
using Builder;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;
using NSubstitute;

public class LuaAbilityHandlerShould
{
    [Fact]
    public void RegisterAbilityWithCardCharacterOrPlayerHandler()
    {
        using var state = Lua54State.Create();
        state.OpenLibraries();

        var abilityService = Substitute.For<IAbilityService>();
        var characterService = Substitute.For<ICharacterService>();
        var serviceProvider = new ServiceCollection()
            .AddSingleton(abilityService)
            .AddSingleton(characterService)
            .BuildServiceProvider();
        new LuaTableBuilder("Ability", state, serviceProvider)
            .MapAbilityFunctions(
                new LuaAbilityDelegates(
                    new LuaFunctionInvoker(),
                    state,
                    serviceProvider),
                state.CreateTable());

        var cardId = new GameCardId(Guid.NewGuid());
        var characterId = new GameCharacterId(Guid.NewGuid());
        var cases = new (string LuaHandler, AbilityHandler Expected)[]
        {
            ($"{{ card = '{cardId}' }}", cardId),
            ($"{{ character = '{characterId}' }}", characterId),
            ("{ player = 1 }", new Player(1)),
        };

        foreach (var (luaHandler, expectedHandler) in cases)
        {
            state.DoString($"Ability.Register({{ type = 1, source = {luaHandler}, handler = {luaHandler} }})");

            abilityService.Received(1).RegisterAbility(
                Arg.Any<AbilityId>(),
                Arg.Is<AbilityHandler>(handler => handler.Equals(expectedHandler)));
        }
    }
}
