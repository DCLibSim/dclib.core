namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaConditionFuncConverter(
    LuaStateAccessor stateAccessor,
    ILuaConverter<AbilityId> abilityIdConverter,
    ILuaConverter<IReadOnlyList<GameCardId>> cardIdGroupConverter,
    ILuaConverter<IReadOnlyList<GameCharacterId>> characterIdGroupConverter,
    ILuaConverter<int> intConverter,
    ILuaConverter<TriggerEvent> triggerEventConverter) : ILuaConverter<ConditionFunc>
{
    public ConditionFunc ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.Function)
        {
            throw new InvalidLuaDataTypeException<ConditionFunc>(source);
        }

        var function = source.Read<LuaFunction>();
        return (ability, player, cards, characters, targetPlayer, trigger, reasonAbility, reasonPlayer) =>
        {
            var result = function.Invoke(
                abilityIdConverter.ConvertToScript(ability),
                intConverter.ConvertToScript((int)player),
                cardIdGroupConverter.ConvertToScript(cards.ToList().AsReadOnly()),
                characterIdGroupConverter.ConvertToScript(characters.ToList().AsReadOnly()),
                OptionalPlayer(targetPlayer),
                trigger is { } triggerEvent ? triggerEventConverter.ConvertToScript(triggerEvent) : LuaValue.Nil,
                reasonAbility is { } reason ? abilityIdConverter.ConvertToScript(reason) : LuaValue.Nil,
                OptionalPlayer(reasonPlayer));

            return result.Length > 0 && result[0].Type is not LuaValueType.Nil && result[0].Read<bool>();
        };
    }

    public LuaValue ConvertToScript(ConditionFunc target) =>
        throw new NotSupportedException("Converting engine condition delegates to Lua is not needed for ability registration.");

    private LuaTable ToTable(IEnumerable<LuaValue> values)
    {
        var state = stateAccessor.State
            ?? throw new InvalidOperationException("The Lua state is not initialized.");
        var table = state.CreateTable();
        var index = 1;
        foreach (var value in values)
        {
            table[index++] = value;
        }

        return table;
    }

    private LuaValue OptionalPlayer(Player? player) =>
        player is { } value ? intConverter.ConvertToScript((int)value) : LuaValue.Nil;
}
