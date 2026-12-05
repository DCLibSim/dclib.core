namespace DCLib.Effects.LuaHost.Functions.Ability.Properties;

using System.Globalization;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

internal static class AbilityPropertyHelpers
{
    public static LuaValue ToLuaArray(ILuaState state, ILuaConverter<int> intConverter, IEnumerable<int> values)
    {
        var table = state.CreateTable();
        var index = 1;
        foreach (var value in values)
        {
            table[index++] = intConverter.ConvertToScript(value);
        }

        return table;
    }

    public static int ToLuaNumber(Archetype value) => int.Parse(value.ToString(), CultureInfo.InvariantCulture);

    public static int ToLuaNumber(Trait value) => int.Parse(value.ToString(), CultureInfo.InvariantCulture);
}
