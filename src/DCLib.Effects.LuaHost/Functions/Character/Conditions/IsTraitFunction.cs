namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>character:IsTrait(trait, ...)</c>: whether the top card of the character has any of the traits.
/// </summary>
internal sealed class IsCharacterTraitFunction : ILuaFunction<IsCharacterTraitFunction.Request>
{
    private readonly ICardService cardService;
    private readonly ICharacterService characterService;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<int> intConverter;

    public sealed record Request(GameCharacterId CharacterId, IReadOnlyList<int> Traits);

    public IsCharacterTraitFunction(ICardService cardService, ICharacterService characterService, ILuaConverter<GameCharacterId> characterConverter, ILuaConverter<int> intConverter)
    {
        this.cardService = cardService;
        this.characterService = characterService;
        this.characterConverter = characterConverter;
        this.intConverter = intConverter;
    }

    public Request Decode(LuaFuncArguments args) => new(
        characterConverter.ConvertToEngine(args[0]),
        Enumerable.Range(1, Math.Max(0, args.Length - 1)).Select(index => intConverter.ConvertToEngine(args[index])).ToList());

    public LuaValue Handle(Request request)
    {
        var traits = cardService.GetTraits(characterService.GetTopCard(request.CharacterId));
        return request.Traits.Any(trait => trait is >= ushort.MinValue and <= ushort.MaxValue && traits.Contains(new Trait((ushort) trait)));
    }
}
