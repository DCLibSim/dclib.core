namespace DCLib.Effects.LuaHost.Functions.Card.Properties;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>card:GetOptionColour()</c>: the colours an Option needs the player to control to be Used, as <c>COLOUR_*</c> flags (0 for a card that is not an Option).
/// Test one colour at a time with <c>&amp;</c>.
/// </summary>
internal sealed class GetOptionColourFunction : ILuaFunction<GetOptionColourFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

    public GetOptionColourFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) => LuaValue.FromNumber((int) cardService.GetOptionColour(request.CardId));
}
