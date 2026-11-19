namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>
/// Converts between a <see cref="TriggerEvent"/> and the whole number a script uses for it.
/// </summary>
/// <remarks>
/// A trigger event is a plain id. NuLua stores every Lua number as a double, which holds a whole number exactly up to 2^53, so ids are kept
/// below 2^31 and cross the boundary unchanged in both directions. Reading is strict: a value that is not a whole number from 0 to
/// <see cref="int.MaxValue"/> is refused, and so is one that is neither a built-in event nor at or above <see cref="TriggerEvent.Custom"/>
/// (for example two built-in events combined with <c>|</c>, which would otherwise be a meaningless id that no event ever matches).
/// </remarks>
internal sealed class LuaTriggerEventConverter : ILuaConverter<TriggerEvent>
{
    public TriggerEvent ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.Number)
        {
            throw new InvalidLuaDataTypeException<TriggerEvent>(source);
        }

        var number = source.Read<double>();
        if (!double.IsFinite(number) || number != Math.Floor(number) || number < 0 || number > int.MaxValue)
        {
            throw new InvalidLuaDataTypeException<TriggerEvent>(
                $"A trigger event must be a whole number from 0 to {int.MaxValue}, but the script gave {number}.");
        }

        var triggerEvent = (TriggerEvent) (uint) number;
        if (triggerEvent != TriggerEvent.None && triggerEvent < TriggerEvent.Custom && !Enum.IsDefined(triggerEvent))
        {
            throw new InvalidLuaDataTypeException<TriggerEvent>(
                $"{number} is not a trigger event. An ability has exactly one trigger event, so register it once for each event instead of " +
                $"combining events with |. Custom events start at {(uint) TriggerEvent.Custom}.");
        }

        return triggerEvent;
    }

    public LuaValue ConvertToScript(TriggerEvent target) => checked((int) (uint) target);
}
