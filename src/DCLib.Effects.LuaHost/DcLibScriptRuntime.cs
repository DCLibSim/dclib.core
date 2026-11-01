namespace DCLib.Effects.LuaHost;

using Ability;
using Builder;
using Card;
using Character;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Converters;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;

// NuLua version of the runtime. It has the same classes as the LuaCSharp version, so use ONE of the two files.
// Only the Lua-facing code differs; every VERIFY below is a NuLua call I could not confirm from its README.
// The README shows Lua54State/Lua55State examples; Lua53State is inferred from the NuLua.Lua53 package name.

/// <summary>
/// The main entry-point and orchestrator for Lua-scripted card abilities.
/// </summary>
/// <remarks>
/// It only creates the services below, installs them into the Lua state, and calls them in order.
/// It does not read ability tables or know what an ability is: that belongs to the registered Lua functions.
/// The Lua constants (ABILITY_TYPE_*, LOCATION_*, ...) are defined by Initialise.lua, not here.
/// NuLua wraps the native Lua runtime, so the state must be disposed: this class owns it.
/// </remarks>
internal sealed class DcLibScriptRuntime : IDisposable
{
    private ILuaState? lua;
    private LuaFunctionInvoker? invoker;
    private LuaTable? cardDefinitions;
    private string? loadingCardNumber;

    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        // The only line that names a Lua version. Lua 5.3 has the `|` operator that Initialise.lua uses.
        // VERIFY: Lua53State.Create() and OpenLibraries().
        var state = Lua54State.Create();
        state.OpenLibraries();

        invoker = new LuaFunctionInvoker();
        InstallCardFunctions(state, serviceProvider);

        var abilityFunctions = state.CreateTable();
        new LuaTableBuilder("Ability", state, serviceProvider)
            .MapAbilityFunctions(
                new LuaAbilityDelegates(
                    invoker,
                    state,
                    serviceProvider),
                abilityFunctions);

        lua = state;
        return Task.CompletedTask;
    }

    public async Task LoadScriptsAsync(
        string initialiseScript,
        Dictionary<string, string> individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        var state = lua ?? throw NotInitialised();

        // VERIFY: DoStringAsync(source). I could not confirm a chunk-name overload, so Lua errors will not name the
        // script as they did with LuaCSharp. Check whether one exists and pass the card number if so.
        await state.DoStringAsync(initialiseScript, cancellationToken: cancellationToken);

        foreach (var card in individualCardScripts)
        {
            loadingCardNumber = card.Key;
            try
            {
                await state.DoStringAsync(card.Value, cancellationToken: cancellationToken);
            }
            finally
            {
                loadingCardNumber = null;
            }
        }
    }

    /// <summary>Registers the abilities that the card number's script defines onto one card instance.</summary>
    /// <returns><c>false</c> if no loaded script defines <paramref name="cardNumber"/>.</returns>
    public async Task<bool> RegisterCardAbilitiesAsync(
        GameCardId card,
        string cardNumber,
        CancellationToken cancellationToken = default)
    {
        if (lua is null)
        {
            throw NotInitialised();
        }

        var definition = cardDefinitions![cardNumber];
        if (definition.Type != LuaValueType.Function)
        {
            return false;
        }

        var cardHandler = lua!.CreateTable();
        cardHandler["card"] = card.ToString();
        await invoker!.InvokeAsync(definition.Read<LuaFunction>(), [cardHandler], cancellationToken);

        return true;
    }

    public void Dispose() => lua?.Dispose();

    private void InstallCardFunctions(Lua54State state, IServiceProvider serviceProvider)
    {
        cardDefinitions = state.CreateTable();
        new LuaTableBuilder("Card", state, serviceProvider).MapCardFunctions(cardDefinitions);

        state.RegisterFunction("GetId", (s, _) =>
        {
            var cardNumber = loadingCardNumber
                ?? throw new InvalidOperationException("GetId() may only be called while a card script is loading.");

            // TODO: the second value is missing; the public API has no numeric card ID for script events.
            s.Push(cardNumber);
            return 1;
        });
    }

    private static InvalidOperationException NotInitialised() => new($"Call {nameof(InitialiseAsync)} first.");
}

/// <summary>
/// Turns Lua functions and numbers into the engine's ability delegates, and the engine's arguments into Lua values.
/// </summary>
/// <remarks>Every engine delegate is synchronous today, so script calls from the engine go through InvokeSync.</remarks>
internal sealed class LuaAbilityDelegates(
    LuaFunctionInvoker invoker,
    Lua54State state,
    IServiceProvider serviceProvider)
{
    /// <summary>A number becomes a constant <see cref="ValueFunc"/>. Null when absent.</summary>
    public ValueFunc? ToValueFunc(LuaValue value)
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

    public TargetFunc ToTargetFunc(Func<LuaFunction> getFunction) =>
        (self, targetCard, targetCharacter, targetPlayer, targetAbility) =>
            IsTruthy(invoker.InvokeSync(
                getFunction(),
                [
                    self.ToString(),
                    targetCard?.ToString() ?? LuaValue.Nil,

                    targetCharacter is { } characterId
                        ? CreateCharacterTarget(characterId)
                        : LuaValue.Nil,

                    targetPlayer is { } player ? ((bool)player ? 1 : 0) : LuaValue.Nil,
                    targetAbility?.ToString() ?? LuaValue.Nil,
                ]));

    private LuaTable CreateCharacterTarget(GameCharacterId characterId)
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

/// <summary>
/// Calls Lua functions from C#. Every call from the engine into a script goes through here.
/// </summary>
internal sealed class LuaFunctionInvoker
{
    /// <summary>Calls a Lua function and returns its first result (nil if none).</summary>
    public async ValueTask<LuaValue> InvokeAsync(
        LuaFunction function,
        LuaValue[] args,
        CancellationToken cancellationToken)
    {
        // VERIFY: the README shows only the synchronous function.Invoke(args). I assumed an InvokeAsync exists
        // because async C# functions need DoStringAsync. If it does not, find the async way to call a LuaFunction.
        var results = await function.InvokeAsync(args, cancellationToken);

        // VERIFY: the result collection's length property (Length or Count).
        return results.Length > 0 ? results[0] : LuaValue.Nil;
    }

    /// <summary>
    /// For the synchronous engine delegates. NuLua already throws a runtime error if the script calls an async
    /// function from a synchronous call, so unlike LuaCSharp there is no hand-written guard here.
    /// </summary>
    public LuaValue InvokeSync(LuaFunction function, LuaValue[] args)
    {
        var results = function.Invoke(args);
        return results.Length > 0 ? results[0] : LuaValue.Nil;
    }
}

/// <summary>Runs an action when disposed, so a service's "current card" is always cleared, even on an error.</summary>
internal sealed class CallScope(Action onDispose) : IDisposable
{
    public void Dispose() => onDispose();
}