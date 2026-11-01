namespace DCLib.Effects.LuaHost.Converters;

using System.Runtime.CompilerServices;
using Builder;
using Character;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// Converts Lua ability values and arguments to and from the engine's ability delegates.
/// </summary>
/// <remarks>Every engine delegate is synchronous today, so script calls from the engine go through InvokeSync.</remarks>
internal sealed class LuaAbilityConverters : IConverter<LuaValue, ValueFunc?>
{
    private readonly ConditionalWeakTable<ValueFunc, LuaValueHolder> sources = new();
    private int nextFunctionId;

    public ValueFunc? ConvertToTarget(LuaValue source, LuaConversionContext context)
    {
        switch (source.Type)
        {
            case LuaValueType.Nil:
                return null;
            case LuaValueType.Number:
            {
                var constant = (int)source.Read<double>();
                int ConstantValue(
                    AbilityId self,
                    GameCardId? targetCard,
                    GameCharacterId? targetCharacter,
                    Player? targetPlayer,
                    AbilityId? targetAbility,
                    Reason targetReason) => constant;
                ValueFunc result = ConstantValue;
                sources.Add(result, new LuaValueHolder(source));
                return result;
            }
            case LuaValueType.Function:
            {
                var functionId = Interlocked.Increment(ref nextFunctionId);
                var functionReference = $"value_{functionId}";
                context.FunctionReferences[functionReference] = source;

                int Evaluate(
                    AbilityId self,
                    GameCardId? targetCard,
                    GameCharacterId? targetCharacter,
                    Player? targetPlayer,
                    AbilityId? targetAbility,
                    Reason targetReason)
                {
                    var arguments = new LuaValue[]
                    {
                        self.ToString(),
                        targetCard?.ToString() ?? LuaValue.Nil,
                        targetCharacter is { } characterId
                            ? CreateCharacterTarget(characterId, context.State, context.Services)
                            : LuaValue.Nil,
                        targetPlayer is { } player ? ((bool)player ? 1 : 0) : LuaValue.Nil,
                        targetAbility?.ToString() ?? LuaValue.Nil,
                        (long)targetReason,
                    };
                    var result = context.Invoker.InvokeSync(
                        context.FunctionReferences[functionReference].Read<LuaFunction>(),
                        arguments);

                    return result.Type == LuaValueType.Number
                        ? (int)result.Read<double>()
                        : throw new InvalidOperationException("An ability value function must return a number.");
                }

                ValueFunc result = Evaluate;
                sources.Add(result, new LuaValueHolder(source));
                return result;
            }
            default:
                throw new NotSupportedException(
                    $"An ability's 'value' must be a number or function, not '{source.Type}'.");
        }
    }

    public LuaValue ConvertToSource(ValueFunc? target, LuaConversionContext context) =>
        target is null
            ? LuaValue.Nil
            : sources.TryGetValue(target, out var source)
                ? source.Value
                : throw new NotSupportedException(
                    "Only ValueFunc instances created by this converter can be converted to Lua.");

    public TargetFunc ToTargetFunc(
        Func<LuaFunction> getFunction,
        LuaFunctionInvoker invoker,
        Lua54State state,
        IServiceProvider serviceProvider) =>
        (self, targetCard, targetCharacter, targetPlayer, targetAbility) =>
            IsTruthy(invoker.InvokeSync(
                getFunction(),
                [
                    self.ToString(),
                    targetCard?.ToString() ?? LuaValue.Nil,

                    targetCharacter is { } characterId
                        ? CreateCharacterTarget(characterId, state, serviceProvider)
                        : LuaValue.Nil,

                    targetPlayer is { } player ? ((bool)player ? 1 : 0) : LuaValue.Nil,
                    targetAbility?.ToString() ?? LuaValue.Nil,
                ]));

    private static LuaTable CreateCharacterTarget(
        GameCharacterId characterId,
        Lua54State state,
        IServiceProvider serviceProvider)
    {
        var target = state.CreateTable();
        state.CreateInstance("Character", serviceProvider, target)
            .MapCharacterFunctions(characterId);
        return target;
    }

    /// <summary>Lua truthiness: everything except nil and false is true.</summary>
    private static bool IsTruthy(LuaValue value) =>
        value.Type != LuaValueType.Nil && !(value.Type == LuaValueType.Boolean && !value.Read<bool>());

    private sealed record LuaValueHolder(LuaValue Value);
}
