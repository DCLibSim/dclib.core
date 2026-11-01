namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Exceptions;
using LuaUserData;
using NuLua;

internal sealed class LuaGameCharacterIdConverter(ILuaState state) : ILuaConverter<GameCharacterId>
{
    public GameCharacterId ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.UserData)
        {
            throw new InvalidLuaDataTypeException<GameCharacterId>(source);
        }

        var id = source.Read<LuaId>();
        return id.Kind is LuaIdKind.Character
            ? new GameCharacterId(id.Value)
            : throw new InvalidLuaDataTypeException<GameCharacterId>(source); // wrong kind of ID
    }

    public LuaValue ConvertToScript(GameCharacterId target) =>
        state.CreateUserData(new LuaId(LuaIdKind.Character, (Guid) target));
}