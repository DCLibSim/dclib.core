namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using Core.Rules.Abstractions.Types;
using Exceptions;
using NuLua;


/// <summary>Where an ability looks for targets: the handler's own side, then the opponent's side.</summary>
internal readonly record struct TargetRange(Location Owner, Location Opponent);

/// <summary>Reads <c>{ ownLocation, opponentLocation }</c> from Lua.</summary>
internal sealed class LuaTargetRangeConverter(ILuaConverter<int> intLuaConverter) : ILuaConverter<TargetRange>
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

    public LuaValue ConvertToScript(TargetRange target) =>
        throw new NotSupportedException("A target range is only ever read from scripts.");
}