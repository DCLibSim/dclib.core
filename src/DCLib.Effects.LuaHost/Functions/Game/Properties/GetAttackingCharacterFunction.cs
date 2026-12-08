namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.GetAttackingCharacter()</c>: the character making the attack that is in progress, or nil when there is none. A Triggered ability on
/// being blocked uses it to tell whether the attacker is its own Digimon: <c>Game.GetAttackingCharacter():GetController()</c>.
/// </summary>
internal sealed class GetAttackingCharacterFunction : ILuaFunction<GetAttackingCharacterFunction.Request>
{
    private readonly IGameStateService gameStateService;
    private readonly ILuaConverter<GameCharacterId> characterConverter;

    public record Request;

    public GetAttackingCharacterFunction(IGameStateService gameStateService, ILuaConverter<GameCharacterId> characterConverter)
    {
        this.gameStateService = gameStateService;
        this.characterConverter = characterConverter;
    }

    public Request Decode(LuaFuncArguments args) => new();

    public LuaValue Handle(Request request) =>
        gameStateService.GetAttackingCharacter() is { } attacker ? characterConverter.ConvertToScript(attacker) : LuaValue.Nil;
}
