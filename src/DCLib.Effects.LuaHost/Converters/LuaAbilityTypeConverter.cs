namespace DCLib.Effects.LuaHost.Converters;

using DCLib.Core.Rules.Abstractions.Types;
using NuLua;

internal sealed class LuaAbilityTypeConverter(LuaIntConverter intConverter)
    : IConverter<LuaValue, AbilityType>
{
    public AbilityType ConvertToTarget(LuaValue value, LuaConversionContext context) =>
        (AbilityType)(intConverter.ConvertToTarget(value, context)
            ?? throw new ArgumentException("An ability needs a 'type'."));

    public LuaValue ConvertToSource(AbilityType value, LuaConversionContext context) =>
        intConverter.ConvertToSource((int)value, context);
}
