namespace DCLib.Effects.LuaHost.Converters;

using Core.Rules.Abstractions.Models;
using Exceptions;
using NuLua;

internal sealed class LuaGameCardIdConverter(ILuaState state) : IConverter<GameCardId>
{
    public GameCardId ConvertToTarget(LuaValue source)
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

    public LuaValue ConvertToSource(GameCardId target) =>
        state.CreateUserData(new LuaId(LuaIdKind.Card, (Guid) target));
}