namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>Game.GetTurnPlayer()</c>: the player whose turn it is, as a player number (<c>PLAYER_ONE</c> or <c>PLAYER_TWO</c>).
/// A "[Your Turn]" effect compares it with the player of its ability: <c>self:GetHandlerPlayer() == Game.GetTurnPlayer()</c>.
/// </summary>
internal sealed class GetTurnPlayerFunction : ILuaFunction<GetTurnPlayerFunction.Request>
{
    private readonly IGameStateService gameStateService;

    public record Request;

    public GetTurnPlayerFunction(IGameStateService gameStateService)
    {
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => new();

    public LuaValue Handle(Request request) => LuaValue.FromNumber((int) gameStateService.GetTurnPlayer());
}
