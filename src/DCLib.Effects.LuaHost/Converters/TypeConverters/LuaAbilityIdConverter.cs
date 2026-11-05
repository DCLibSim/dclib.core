namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Exceptions;
using LuaUserData;
using NuLua;

internal sealed class LuaAbilityIdConverter(ILuaState state) : ILuaConverter<AbilityId>
{
    public AbilityId ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.UserData)
        {
            throw new InvalidLuaDataTypeException<AbilityId>(source);
        }

        var id = source.Read<LuaId>();
        return id.Kind is LuaIdKind.Ability
            ? new AbilityId(id.Value)
            : throw new InvalidLuaDataTypeException<AbilityId>(source); // wrong kind of ID
    }

    public LuaValue ConvertToScript(AbilityId target) =>
        state.CreateUserData(new LuaId(LuaIdKind.Ability, (Guid) target));
}
