namespace DCLib.Effects.LuaHost.Functions.Character.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters.LuaUserData;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>
/// <c>character:Merge(material)</c>: adds a DNA Digivolution material under the character's own cards. The material is either a character
/// or a card, and the engine tells which from the kind of id, so a script runs the same call for both:
/// a character leaves the field (which effects and interrupting abilities can stop) and its whole stack goes under the character's cards,
/// and a card (for example, one from the hand) goes under the character's cards on its own.
/// Returns true if it was merged, false if it was refused. It only moves the cards: the cost, the draw and the Digivolved trigger event
/// belong to the Procedure or effect that runs it.
/// </summary>
internal sealed class MergeFunction : IAsyncLuaFunction<MergeFunction.Request>
{
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ICharacterService characterService;

    /// <param name="CharacterId">The character that receives the material.</param>
    /// <param name="MaterialCharacter">The material, when it is a character.</param>
    /// <param name="MaterialCard">The material, when it is a card.</param>
    public record Request(GameCharacterId CharacterId, GameCharacterId? MaterialCharacter, GameCardId? MaterialCard);

    public MergeFunction(
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<GameCardId> cardConverter,
        ICharacterService characterService)
    {
        this.characterConverter = characterConverter;
        this.cardConverter = cardConverter;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        var characterId = characterConverter.ConvertToEngine(args[0]);
        var material = args[1];
        if (material.Type is not LuaValueType.UserData)
        {
            throw new InvalidLuaDataTypeException<GameCharacterId>(material);
        }

        return material.Read<LuaId>().Kind switch
        {
            LuaIdKind.Card => new Request(characterId, null, cardConverter.ConvertToEngine(material)),
            LuaIdKind.Character => new Request(characterId, characterConverter.ConvertToEngine(material), null),
            _ => throw new InvalidLuaDataTypeException<GameCharacterId>(material),
        };
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        request.MaterialCharacter is { } character
            ? await characterService.MergeCharacters(request.CharacterId, character, cancellationToken)
            : characterService.AddToDigivolutionCard(request.CharacterId, request.MaterialCard!.Value);
}
