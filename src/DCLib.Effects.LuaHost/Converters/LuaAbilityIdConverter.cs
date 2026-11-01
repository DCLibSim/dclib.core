namespace DCLib.Effects.LuaHost.Converters;

using Core.Rules.Abstractions.Models;
using Exceptions;
using NuLua;

internal sealed class LuaAbilityIdConverter(ILuaState state) : ILuaConverter<AbilityId>
{
    public AbilityId ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.UserData)
        {
            throw new InvalidLuaDataTypeException<GameCardId>(source);
        }

        var id = source.Read<LuaId>();
        return id.Kind is LuaIdKind.Card
            ? new AbilityId(id.Value)
            : throw new InvalidLuaDataTypeException<AbilityId>(source); // wrong kind of ID
    }

    public LuaValue ConvertToScript(AbilityId target) =>
        state.CreateUserData(new LuaId(LuaIdKind.Card, (Guid) target));
}