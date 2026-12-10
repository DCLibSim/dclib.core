namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Exceptions;
using LuaUserData;
using NuLua;

/// <summary>
/// Converts an ability's label object between Lua and the engine.
/// </summary>
/// <remarks>
/// <para>The engine stores the identifier itself, so its type says what it is and nothing has to be remembered here.
/// In Lua a label object is:</para>
/// <list type="bullet">
/// <item>an ability, card or character ID (the same userdata, with the same methods, as everywhere else);</item>
/// <item>nil for <see cref="LabelObject.None"/>.</item>
/// </list>
/// <para>A <see cref="CardFieldId"/> has no Lua representation, so a label object holding one cannot be handed to Lua.</para>
/// </remarks>
internal sealed class LuaLabelObjectConverter(
    ILuaConverter<AbilityId> abilityIdConverter,
    ILuaConverter<GameCardId> cardIdConverter,
    ILuaConverter<GameCharacterId> characterIdConverter) : ILuaConverter<LabelObject>
{
    public LabelObject ConvertToEngine(LuaValue source)
    {
        switch (source.Type)
        {
            case LuaValueType.Nil:
                return LabelObject.None;
            case LuaValueType.UserData:
                var id = source.Read<LuaId>();
                return id.Kind switch
                {
                    LuaIdKind.Ability => new AbilityId(id.Value),
                    LuaIdKind.Card => new GameCardId(id.Value),
                    LuaIdKind.Character => new GameCharacterId(id.Value),
                    _ => throw new InvalidLuaDataTypeException<LabelObject>(source),
                };
            default:
                throw new InvalidLuaDataTypeException<LabelObject>(source);
        }
    }

    public LuaValue ConvertToScript(LabelObject target) => target.Value switch
    {
        null => LuaValue.Nil,
        AbilityId abilityId => abilityIdConverter.ConvertToScript(abilityId),
        GameCardId gameCardId => cardIdConverter.ConvertToScript(gameCardId),
        GameCharacterId gameCharacterId => characterIdConverter.ConvertToScript(gameCharacterId),
        _ => throw new NotSupportedException($"A label object of type '{target.Value.GetType().Name}' has no Lua representation."),
    };
}
