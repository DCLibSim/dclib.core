namespace DCLib.Effects.LuaHost.Functions.Card.Conditions;

using Converters.ParameterConverters;
using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>card:IsColour(colours)</c>: whether the card has AT LEAST ONE of the colours in the mask, so <c>COLOUR_RED | COLOUR_YELLOW</c> is "red or yellow".
/// A single colour is the usual case. An empty mask (0) is false.
/// </summary>
internal sealed class IsColourFunction : ILuaFunction<IsColourFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request(
        [LuaFuncArgument(0)] GameCardId CardId,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Colour Colour);

    public IsColourFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        (cardService.GetColour(request.CardId) & request.Colour) != 0;
}
