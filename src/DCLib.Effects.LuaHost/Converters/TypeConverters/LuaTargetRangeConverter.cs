namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Builder;
using Core.Rules.Abstractions.Types;
using Exceptions;
using NuLua;

/// <summary>Where an ability looks for targets: the handler's own side, then the opponent's side.</summary>
internal readonly record struct TargetRange(Location Owner, Location Opponent);

/// <summary>Reads and writes <c>{ ownLocation, opponentLocation }</c>.</summary>
internal sealed class LuaTargetRangeConverter(
    LuaStateAccessor stateAccessor,
    ILuaConverter<int> intLuaConverter) : ILuaConverter<TargetRange>
{
    public TargetRange ConvertToEngine(LuaValue source)
    {
        if (!source.TryRead<LuaTable>(out var table) || table.Length != 2)
        {
            throw new InvalidLuaDataTypeException<TargetRange>(source);
        }

        return new TargetRange(
            (Location)intLuaConverter.ConvertToEngine(table[1]),
            (Location)intLuaConverter.ConvertToEngine(table[2]));
    }

    public LuaValue ConvertToScript(TargetRange target)
    {
        var state = stateAccessor.State
            ?? throw new InvalidOperationException("The Lua state is not initialized.");
        var table = state.CreateTable();
        table[1] = intLuaConverter.ConvertToScript((int)target.Owner);
        table[2] = intLuaConverter.ConvertToScript((int)target.Opponent);
        return table;
    }
}
