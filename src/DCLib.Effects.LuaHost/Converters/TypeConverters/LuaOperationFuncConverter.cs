namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaOperationFuncConverter(
    LuaStateAccessor stateAccessor,
    ILuaConverter<AbilityId> abilityIdConverter,
    ILuaConverter<IReadOnlyList<GameCardId>> cardIdGroupConverter,
    ILuaConverter<IReadOnlyList<GameCharacterId>> characterIdGroupConverter,
    ILuaConverter<int> intConverter) : ILuaConverter<OperationFunc>
{
    public OperationFunc ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.Function)
        {
            throw new InvalidLuaDataTypeException<OperationFunc>(source);
        }

        var function = source.Read<LuaFunction>();
        return async (ability, player, cards, characters, targetPlayer, reasonAbility, eventReason, reasonPlayer) =>
        {
            // The operation may call an async engine function, which suspends the script until the engine is done.
            LuaValue[] arguments =
            [
                abilityIdConverter.ConvertToScript(ability),
                intConverter.ConvertToScript((int)player),
                cardIdGroupConverter.ConvertToScript(cards.ToList().AsReadOnly()),
                characterIdGroupConverter.ConvertToScript(characters.ToList().AsReadOnly()),
                OptionalPlayer(targetPlayer),
                reasonAbility is { } reason ? abilityIdConverter.ConvertToScript(reason) : LuaValue.Nil,
                intConverter.ConvertToScript(checked((int)(ulong)eventReason)),
                OptionalPlayer(reasonPlayer),
            ];

            var result = await function.InvokeAsync(arguments, CancellationToken.None);

            // A number is the result and false means nothing happened. Anything else, including no result, counts as performed.
            return result.Length == 0 ? 1 : result[0].Type switch
            {
                LuaValueType.Number => intConverter.ConvertToEngine(result[0]),
                LuaValueType.Boolean => result[0].Read<bool>() ? 1 : 0,
                _ => 1,
            };
        };
    }

    public LuaValue ConvertToScript(OperationFunc target) =>
        throw new NotSupportedException("Converting engine operation delegates to Lua is not needed for ability registration.");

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
