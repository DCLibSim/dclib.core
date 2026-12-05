namespace DCLib.Effects.LuaHost.Functions.Card.Conditions;

using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>
/// <c>card:IsTrait(trait, ...)</c>: whether the card has at least one of the traits (any number of traits can be passed, and one match is enough).
/// Built on the public service's <see cref="ICardService.GetTraits"/>, so the interpreter does the matching and scripts never see the list.
/// </summary>
internal sealed class IsTraitFunction : ILuaFunction<IsTraitFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<int> intConverter;

    public sealed record Request(GameCardId CardId, IReadOnlyList<int> Traits);

    public IsTraitFunction(ICardService cardService, ILuaConverter<GameCardId> cardConverter, ILuaConverter<int> intConverter)
    {
        this.cardService = cardService;
        this.cardConverter = cardConverter;
        this.intConverter = intConverter;
    }

    public Request Decode(LuaFuncArguments args)
    {
        if (args.Length < 2)
        {
            throw new InvalidLuaDataTypeException<Request>("card:IsTrait needs at least one trait.");
        }

        var traits = new List<int>(args.Length - 1);
        for (var index = 1; index < args.Length; index++)
        {
            traits.Add(intConverter.ConvertToEngine(args[index]));
        }

        return new Request(cardConverter.ConvertToEngine(args[0]), traits);
    }

    public LuaValue Handle(Request request)
    {
        var cardTraits = cardService.GetTraits(request.CardId);
        return request.Traits.Any(trait => trait is >= ushort.MinValue and <= ushort.MaxValue && cardTraits.Contains(new Trait((ushort) trait)));
    }
}
