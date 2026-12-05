namespace DCLib.Effects.LuaHost.Functions.Card.Properties;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary><c>card:GetDP()</c>: the DP printed on the card, like <c>character:GetDP()</c>.</summary>
internal sealed class GetDpFunction : ILuaFunction<GetDpFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

    public GetDpFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) => LuaValue.FromNumber(cardService.GetDp(request.CardId));
}
