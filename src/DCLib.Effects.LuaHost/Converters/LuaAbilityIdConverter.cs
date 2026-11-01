namespace DCLib.Effects.LuaHost.Converters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaAbilityIdConverter : IConverter<LuaValue, AbilityId>
{
    public AbilityId ConvertToTarget(LuaValue value, LuaConversionContext context) =>
        value.Type != LuaValueType.String
            ? throw new InvalidLuaDataTypeException<AbilityId>(value)
            : new AbilityId(Guid.Parse(value.Read<string>()));

    public LuaValue ConvertToSource(AbilityId value, LuaConversionContext context) =>
        value.ToString();
}
