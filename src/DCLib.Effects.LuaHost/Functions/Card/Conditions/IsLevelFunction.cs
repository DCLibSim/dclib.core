namespace DCLib.Effects.LuaHost.Functions.Card.Conditions;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary><c>card:IsLevel(level)</c>: whether the card's printed level is the level.</summary>
internal sealed class IsLevelFunction : ILuaFunction<IsLevelFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaFuncArgumentsReader requestReader;

    public sealed record Request(
        [LuaFuncArgument(0)] GameCardId CardId,
        [LuaFuncArgument(1)] int Level);

    public IsLevelFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
    {
        this.cardService = cardService;
        this.requestReader = requestReader;
    }

    public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

    public LuaValue Handle(Request request) => cardService.GetLevel(request.CardId) == request.Level;
}
