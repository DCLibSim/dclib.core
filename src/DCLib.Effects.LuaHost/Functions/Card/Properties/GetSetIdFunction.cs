namespace DCLib.Effects.LuaHost.Functions.Card.Properties;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>card:GetSetId()</c>: the set number the card is printed with, such as "ST1-03", which is the key of its script table in <c>CardScripts</c>.
/// </summary>
internal sealed class GetSetIdFunction : ILuaFunction<GetSetIdFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

    public GetSetIdFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) => cardService.GetSetId(request.CardId);
}
