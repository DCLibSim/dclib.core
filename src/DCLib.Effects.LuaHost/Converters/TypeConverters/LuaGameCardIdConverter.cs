namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Exceptions;
using LuaUserData;
using NuLua;

internal sealed class LuaGameCardIdConverter(ILuaState state) : ILuaConverter<GameCardId>
{
    public GameCardId ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.UserData)
        {
            throw new InvalidLuaDataTypeException<GameCardId>(source);
        }

        var id = source.Read<LuaId>();
        return id.Kind is LuaIdKind.Card
            ? new GameCardId(id.Value)
            : throw new InvalidLuaDataTypeException<GameCardId>(source); // wrong kind of ID
    }

    public LuaValue ConvertToScript(GameCardId target) =>
        state.CreateUserData(new LuaId(LuaIdKind.Card, (Guid) target));
}