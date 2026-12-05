namespace DCLib.Effects.LuaHost.Functions.Character.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>character:AddToDigivolutionCard(card [, index])</c>: places the card among the character's digivolution cards, as
/// <see cref="ICharacterService.AddToDigivolutionCard"/> does. <c>index</c> is <c>FIELD_INDEX_FIRST</c> for directly under the top card,
/// another position counted from there, or <c>FIELD_INDEX_LAST</c> (the default) for the bottom. It is only the move: no cost is paid and no
/// event is raised. Returns true if the card was added, and false if the move was not allowed (for example, either card is a token).
/// </summary>
internal sealed class AddToDigivolutionCardFunction : ILuaFunction<AddToDigivolutionCardFunction.Request>
{
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<int> intConverter;
    private readonly ICharacterService characterService;

    public sealed record Request(GameCharacterId CharacterId, GameCardId CardId, int Index);

    public AddToDigivolutionCardFunction(
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<int> intConverter,
        ICharacterService characterService)
    {
        this.characterConverter = characterConverter;
        this.cardConverter = cardConverter;
        this.intConverter = intConverter;
        this.characterService = characterService;
    }

    // The index is optional, so the arguments are read by hand.
    public Request Decode(LuaFuncArguments args) => new(
        characterConverter.ConvertToEngine(args[0]),
        cardConverter.ConvertToEngine(args[1]),
        args.Length > 2 && args[2].Type is not LuaValueType.Nil ? intConverter.ConvertToEngine(args[2]) : FieldIndex.Last);

    public LuaValue Handle(Request request) => characterService.AddToDigivolutionCard(request.CharacterId, request.CardId, request.Index);
}
