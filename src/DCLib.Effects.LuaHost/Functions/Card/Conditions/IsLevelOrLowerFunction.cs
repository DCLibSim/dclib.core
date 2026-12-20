namespace DCLib.Effects.LuaHost.Functions.Card.Conditions;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>card:IsLevelOrLower(level)</c>: whether the card's printed level is the level or lower. A card with no level (a Tamer or an Option) is false.
/// </summary>
internal sealed class IsLevelOrLowerFunction : ILuaFunction<IsLevelOrLowerFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request(
        [LuaFuncArgument(0)] GameCardId CardId,
        [LuaFuncArgument(1)] int Level);

    public IsLevelOrLowerFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        cardService.GetLevel(request.CardId) is { } level && level <= request.Level;
}
