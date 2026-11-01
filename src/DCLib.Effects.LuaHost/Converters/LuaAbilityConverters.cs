namespace DCLib.Effects.LuaHost.Converters;

using Builder;
using Character;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// Converts Lua ability values and arguments to and from the engine's ability delegates.
/// </summary>
/// <remarks>Every engine delegate is synchronous today, so script calls from the engine go through InvokeSync.</remarks>
internal static class LuaAbilityConverters
{
    /// <summary>A number becomes a constant <see cref="ValueFunc"/>. Null when absent.</summary>
    public static ValueFunc? ToValueFunc(LuaValue value)
    {
        if (value.Type == LuaValueType.Number)
        {
            var constant = (int)value.Read<double>();
            return (_, _, _, _, _, _) => constant;
        }

        // TODO: value as a function needs the ValueFunc arguments converted for Lua, like ToTargetFunc does.
        return value.Type == LuaValueType.Nil
            ? null
            : throw new NotSupportedException("An ability's 'value' must be a number for now.");
    }

    public static TargetFunc ToTargetFunc(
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
}
