namespace DCLib.Effects.LuaHost.Functions.Card.Properties;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary><c>card:GetUseCost()</c>: the memory cost to Use the card as an Option, or nil if it has none.</summary>
internal sealed class GetUseCostFunction : ILuaFunction<GetUseCostFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

    public GetUseCostFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        cardService.GetUseCost(request.CardId) is { } cost ? LuaValue.FromNumber(cost) : LuaValue.Nil;
}
