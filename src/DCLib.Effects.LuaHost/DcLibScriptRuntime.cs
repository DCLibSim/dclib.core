namespace DCLib.Effects.LuaHost;

using System.Diagnostics.CodeAnalysis;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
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
/// It does not read ability tables or know what an ability is: that belongs to <see cref="LuaAbilityService"/>.
/// To add a public service, write an <see cref="ILuaPublicService"/> and add it to the list in
/// <see cref="InitialiseAsync"/>.
/// The Lua constants (ABILITY_TYPE_*, LOCATION_*, ...) are defined by Initialise.lua, not here.
/// NuLua wraps the native Lua runtime, so the state must be disposed: this class owns it.
/// </remarks>
internal sealed class DcLibScriptRuntime : IDisposable
{
    private ILuaState? lua;
    private LuaFunctionInvoker? invoker;
    private LuaCardService? cards;
    private LuaAbilityService? abilities;

    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        // The only line that names a Lua version. Lua 5.3 has the `|` operator that Initialise.lua uses.
        // VERIFY: Lua53State.Create() and OpenLibraries().
        var state = Lua54State.Create();
        state.OpenLibraries();

        invoker = new LuaFunctionInvoker();
        cards = new LuaCardService();
        abilities = new LuaAbilityService(
            serviceProvider.GetRequiredService<IAbilityService>(),
            new LuaAbilityDelegates(
                invoker,
                state,
                serviceProvider.GetRequiredService<ICharacterService>()));

        foreach (var publicService in new ILuaPublicService<Lua54State>[] { cards, abilities })
        {
            publicService.Install(state);
        }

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
            // var cardNumber = CardNumberOfScript(index);
            using (cards!.BeginLoading(card.Key))
            {
                await state.DoStringAsync(card.Value, cancellationToken: cancellationToken);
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

        if (!cards!.TryGetDefinition(cardNumber, out var define))
        {
            return false;
        }

        using (abilities!.BeginRegistration(card))
        {
            await invoker!.InvokeAsync(define, [card.ToString()], cancellationToken);
        }

        return true;
    }

    public void Dispose() => lua?.Dispose();

    private static InvalidOperationException NotInitialised() => new($"Call {nameof(InitialiseAsync)} first.");
}

/// <summary>
/// A group of functions that scripts can call. Each public service installs its own Lua table or functions.
/// </summary>
internal interface ILuaPublicService<in TState> where TState : ILuaState
{
    /// <summary>Adds this service's functions to the Lua state's globals.</summary>
    public void Install(TState state);
}

/// <summary>
/// The Card table and GetId(): how a script says which card it defines, and where that definition is kept.
/// </summary>
internal sealed class LuaCardService : ILuaPublicService<Lua54State>
{
    private LuaTable? definitions;

    private string? loadingCardNumber;

    /// <summary>While the returned scope is open, GetId() returns <paramref name="cardNumber"/>.</summary>
    public IDisposable BeginLoading(string cardNumber)
    {
        loadingCardNumber = cardNumber;
        return new CallScope(() => loadingCardNumber = null);
    }

    public bool TryGetDefinition(string cardNumber, [NotNullWhen(true)] out LuaFunction? define)
    {
        var value = definitions is { } table ? table[cardNumber] : LuaValue.Nil;
        define = value.Type == LuaValueType.Function ? value.Read<LuaFunction>() : null;
        return define is not null;
    }

    public void Install(Lua54State state)
    {
        // Keep definitions rooted in the runtime's Lua state beyond the callback that defines them.
        definitions = state.CreateTable();

        // local setId, id = GetId()
        // NuLua functions take the state and the arguments, push their results, and return how many they pushed.
        state.RegisterFunction("GetId", (s, args) =>
        {
            var cardNumber = loadingCardNumber
                ?? throw new InvalidOperationException("GetId() may only be called while a card script is loading.");

            // TODO: the second value (id) is missing: nothing in Abstractions gives a card a numeric id.
            // Decide where it comes from (scripts want it for EVENT_CUSTOM + id) and push it as well.
            s.Push(cardNumber);
            return 1;
        });

        // Card.Define(setId, function() ... end)
        // VERIFY: CreateTable(), CreateFunction(...) with the same (state, args) shape as RegisterFunction, and
        // assigning both into a table with an indexer. The README says CreateFunction exists but not its signature.
        var card = state.CreateTable();
        card["Define"] = state.CreateFunction<Lua54State>((_, args) =>
        {
            definitions[args[0].Read<string>()] = args[1];
            return 0;
        });
        state["Card"] = card;
    }
}

/// <summary>
/// The Ability table: turns a script's ability table into calls on <see cref="IAbilityService"/>.
/// </summary>
internal sealed class LuaAbilityService(IAbilityService abilityService, LuaAbilityDelegates delegates)
    : ILuaPublicService<Lua54State>
{
    private GameCardId? registeringCard;
    private LuaTable? functions;
    private int nextFunctionId;

    /// <summary>While the returned scope is open, Ability.Register attaches abilities to <paramref name="card"/>.</summary>
    public IDisposable BeginRegistration(GameCardId card)
    {
        registeringCard = card;
        return new CallScope(() => registeringCard = null);
    }

    public void Install(Lua54State state)
    {
        functions = state.CreateTable();
        var ability = state.CreateTable();
        ability["Register"] = state.CreateFunction((s, args) =>
        {
            var card = registeringCard
                ?? throw new InvalidOperationException("Ability.Register may only be called inside Card.Define.");

            var id = Register(card, args[0].Read<LuaTable>());
            s.Push(id.ToString());
            return 1;
        });
        state["Ability"] = ability;
    }

    /// <summary>Creates the ability from the script's table, sets each property present, then registers it.</summary>
    private AbilityId Register(GameCardId registeringCard, LuaTable spec)
    {
        var source = ReadAbilityHandler(spec["source"], registeringCard);
        var handler = ReadAbilityHandler(spec["handler"], registeringCard);
        var id = abilityService.CreateAbility(source);

        abilityService.SetAbilityType(
            id,
            (AbilityType)(ReadInt(spec["type"]) ?? throw new ArgumentException("An ability needs a 'type'.")));

        if (ReadInt(spec["modifier"]) is { } modifier)
        {
            abilityService.SetAbilityTypeModifier(id, (AbilityTypeModifier)modifier);
        }

        if (ReadInt(spec["location"]) is { } location)
        {
            abilityService.SetLocation(id, (Location)location);
        }

        if (ReadInt(spec["effect"]) is { } effect)
        {
            abilityService.SetEffect(id, (AppliedEffect)effect);
        }

        // TODO: spec["timing"] (TIMING_YOURTURN in ST1-03.lua) is not applied. Ability.CategoryTiming exists but
        // IAbilityService has no setter for it. Add SetTiming(AbilityId, Timing) and call it here.

        if (delegates.ToValueFunc(spec["value"]) is { } value)
        {
            abilityService.SetValue(id, value);
        }

        if (spec["target"].Type == LuaValueType.Function)
        {
            var functionId = ++nextFunctionId;
            functions![functionId] = spec["target"];
            abilityService.SetTarget(id, delegates.ToTargetFunc(() => functions[functionId].Read<LuaFunction>()));
        }

        abilityService.RegisterAbility(id, handler);
        return id;
    }

    private static AbilityHandler ReadAbilityHandler(LuaValue value, GameCardId fallback)
    {
        if (value.Type == LuaValueType.Nil)
        {
            return fallback;
        }

        if (value.Type != LuaValueType.Table)
        {
            return new GameCardId(Guid.Parse(value.Read<string>()));
        }

        var handler = value.Read<LuaTable>();
        var card = handler["card"];
        var character = handler["character"];
        var player = handler["player"];
        var typeCount = (card.Type != LuaValueType.Nil ? 1 : 0)
            + (character.Type != LuaValueType.Nil ? 1 : 0)
            + (player.Type != LuaValueType.Nil ? 1 : 0);

        if (typeCount != 1)
        {
            throw new ArgumentException("A typed ability handler must specify exactly one of 'card', 'character', or 'player'.");
        }

        if (card.Type != LuaValueType.Nil)
        {
            return new GameCardId(Guid.Parse(card.Read<string>()));
        }

        if (character.Type != LuaValueType.Nil)
        {
            return new GameCharacterId(Guid.Parse(character.Read<string>()));
        }

        return ReadInt(player) switch
        {
            0 => new Player(0),
            1 => new Player(1),
            _ => throw new ArgumentException("A player ability handler must be 0 or 1."),
        };
    }

    // VERIFY: LuaValueType.Number and Read<double>() on a Lua 5.3 integer. Lua 5.3 has an integer subtype, so an
    // integer such as `1` may need Read<long>() instead.
    private static int? ReadInt(LuaValue value) =>
        value.Type == LuaValueType.Number ? (int)value.Read<double>() : null;
}

/// <summary>
/// Turns Lua functions and numbers into the engine's ability delegates, and the engine's arguments into Lua values.
/// </summary>
/// <remarks>Every engine delegate is synchronous today, so script calls from the engine go through InvokeSync.</remarks>
internal sealed class LuaAbilityDelegates(
    LuaFunctionInvoker invoker,
    Lua54State state,
    ICharacterService characterService)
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
        target["IsColour"] = state.CreateFunction((s, args) =>
        {
            var requestedColour = (DCLib.Core.Data.Types.Colour)ReadInt(args[1])!.Value;
            s.Push((characterService.GetColour(characterId) & requestedColour) != 0);
            return 1;
        });
        target["IsLevel"] = state.CreateFunction((s, args) =>
        {
            var requestedLevel = ReadInt(args[1])!.Value;
            s.Push(characterService.GetLevel(characterId) == requestedLevel);
            return 1;
        });
        return target;
    }

    private static int? ReadInt(LuaValue value) =>
        value.Type == LuaValueType.Number ? (int)value.Read<double>() : null;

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