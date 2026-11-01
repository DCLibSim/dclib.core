namespace DCLib.Effects.LuaHost.UnitTests;

using Ability;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost;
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
        var abilityRuntime = new LuaAbilityService(
            abilityService,
            new LuaAbilityDelegates(
                new LuaFunctionInvoker(),
                state,
                Substitute.For<ICharacterService>()));
        abilityRuntime.Install(state);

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
            using (abilityRuntime.BeginRegistration(new GameCardId(Guid.NewGuid())))
            {
                state.DoString($"Ability.Register({{ type = 1, source = {luaHandler}, handler = {luaHandler} }})");
            }

            abilityService.Received(1).RegisterAbility(
                Arg.Any<AbilityId>(),
                Arg.Is<AbilityHandler>(handler => handler.Equals(expectedHandler)));
        }
    }
}
