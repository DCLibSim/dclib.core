namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>
/// Converts between an engine list of abilities and a plain Lua array: a table indexed from 1 with no metatable, so <c>#list</c>,
/// <c>ipairs</c> and <c>list[1]</c> work as they do on any table. Abilities are rare enough that they do not need a group type
/// (unlike cards and characters, see <c>LuaGroupConverter</c>).
/// </summary>
internal sealed class LuaAbilityListConverter(
    LuaStateAccessor stateAccessor,
    ILuaConverter<AbilityId> abilityIdConverter) : ILuaConverter<IReadOnlyList<AbilityId>>
{
    public IReadOnlyList<AbilityId> ConvertToEngine(LuaValue source)
    {
        if (!source.TryRead<LuaTable>(out var table))
        {
            throw new InvalidLuaDataTypeException<IReadOnlyList<AbilityId>>(source);
        }

        var abilities = new List<AbilityId>();
        for (var index = 1; index <= (int) table.Length; index++)
        {
            abilities.Add(abilityIdConverter.ConvertToEngine(table[index]));
        }

        return abilities;
    }

    public LuaValue ConvertToScript(IReadOnlyList<AbilityId> target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var state = stateAccessor.State
            ?? throw new InvalidOperationException("The Lua state is not initialized.");
        var table = state.CreateTable();
        for (var index = 0; index < target.Count; index++)
        {
            table[index + 1] = abilityIdConverter.ConvertToScript(target[index]);
        }

        return table;
    }
}
