namespace DCLib.Effects.LuaHost;

using System.Diagnostics.CodeAnalysis;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using Lua;
using Lua.Standard;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The main entry-point and orchestrator for Lua-scripted card abilities.
/// </summary>
/// <remarks>
/// It only creates the services below, installs them into the Lua state, and calls them in order.
/// It does not read ability tables or know what an ability is: that belongs to <see cref="LuaAbilityService"/>.
/// To add a public service, write an <see cref="ILuaPublicService"/> and add it to the list in
/// <see cref="InitialiseAsync"/>.
/// The Lua constants (ABILITY_TYPE_*, LOCATION_*, ...) are defined by Initialise.lua, not here.
/// </remarks>
internal sealed class DcLibScriptRuntime
{
    private LuaState? lua;
    private LuaFunctionInvoker? invoker;
    private LuaCardService? cards;
    private LuaAbilityService? abilities;

    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var state = LuaState.Create();
        state.OpenStandardLibraries();

        invoker = new LuaFunctionInvoker(state);
        cards = new LuaCardService();
        abilities = new LuaAbilityService(
            serviceProvider.GetRequiredService<IAbilityService>(),
            new LuaAbilityDelegates(invoker));

        foreach (var publicService in new ILuaPublicService[] { cards, abilities })
        {
            publicService.Install(state);
        }

        lua = state;
        return Task.CompletedTask;
    }

    public async Task LoadScriptsAsync(
        string initialiseScript,
        string[] individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        var state = lua ?? throw NotInitialised();

        // VERIFY: DoStringAsync(source, chunkName, ct).
        await state.DoStringAsync(initialiseScript, "Initialise", cancellationToken);

        for (var index = 0; index < individualCardScripts.Length; index++)
        {
            var cardNumber = CardNumberOfScript(index);
            using (cards!.BeginLoading(cardNumber))
            {
                await state.DoStringAsync(individualCardScripts[index], cardNumber, cancellationToken);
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
            await invoker!.InvokeAsync(define, [], cancellationToken);
        }

        return true;
    }

    // TODO: GetId() needs the card number of the script being loaded, but individualCardScripts carries no names:
    // the tests pass only [agumonScript]. Change the contract so each script arrives with its card number (for
    // example a dictionary keyed by card number, or the file name), and return it here.
    private static string CardNumberOfScript(int index) =>
        throw new NotImplementedException("See the TODO on CardNumberOfScript.");

    private static InvalidOperationException NotInitialised() => new($"Call {nameof(InitialiseAsync)} first.");
}

/// <summary>
/// A group of functions that scripts can call. Each public service installs its own Lua table or functions.
/// </summary>
internal interface ILuaPublicService
{
    /// <summary>Adds this service's functions to the Lua state's globals.</summary>
    void Install(LuaState state);
}

/// <summary>
/// The Card table and GetId(): how a script says which card it defines, and where that definition is kept.
/// </summary>
internal sealed class LuaCardService : ILuaPublicService
{
    private readonly Dictionary<string, LuaFunction> definitions = new();

    private string? loadingCardNumber;

    /// <summary>While the returned scope is open, GetId() returns <paramref name="cardNumber"/>.</summary>
    public IDisposable BeginLoading(string cardNumber)
    {
        loadingCardNumber = cardNumber;
        return new CallScope(() => loadingCardNumber = null);
    }

    public bool TryGetDefinition(string cardNumber, [NotNullWhen(true)] out LuaFunction? define) =>
        definitions.TryGetValue(cardNumber, out define);

    public void Install(LuaState state)
    {
        // local setId, id = GetId()
        state.Environment["GetId"] = new LuaFunction((context, ct) =>
        {
            var cardNumber = loadingCardNumber
                ?? throw new InvalidOperationException("GetId() may only be called while a card script is loading.");

            // TODO: the second value (id) is missing: nothing in Abstractions gives a card a numeric id.
            // Decide where it comes from (scripts want it for EVENT_CUSTOM + id) and return it as well.
            return new(context.Return(cardNumber));
        });

        // Card.Define(setId, function() ... end)
        var card = new LuaTable();
        card["Define"] = new LuaFunction((context, ct) =>
        {
            definitions[context.GetArgument<string>(0)] = context.GetArgument<LuaFunction>(1);
            return new(context.Return());
        });
        state.Environment["Card"] = card;
    }
}

/// <summary>
/// The Ability table: turns a script's ability table into calls on <see cref="IAbilityService"/>.
/// </summary>
internal sealed class LuaAbilityService(IAbilityService abilityService, LuaAbilityDelegates delegates)
    : ILuaPublicService
{
    private GameCardId? registeringCard;

    /// <summary>While the returned scope is open, Ability.Register attaches abilities to <paramref name="card"/>.</summary>
    public IDisposable BeginRegistration(GameCardId card)
    {
        registeringCard = card;
        return new CallScope(() => registeringCard = null);
    }

    public void Install(LuaState state)
    {
        var ability = new LuaTable();
        ability["Register"] = new LuaFunction((context, ct) =>
        {
            var handler = registeringCard
                ?? throw new InvalidOperationException("Ability.Register may only be called inside Card.Define.");

            var id = Register(handler, context.GetArgument<LuaTable>(0));
            return new(context.Return(id.ToString()));
        });
        state.Environment["Ability"] = ability;
    }

    /// <summary>Creates the ability from the script's table, sets each property present, then registers it.</summary>
    private AbilityId Register(GameCardId card, LuaTable spec)
    {
        // ASSUMED: a printed ability has the card as both its source and its handler.
        var id = abilityService.CreateAbility(card);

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

        if (spec["target"].TryRead<LuaFunction>(out var target))
        {
            abilityService.SetTarget(id, delegates.ToTargetFunc(target));
        }

        abilityService.RegisterAbility(id, card);
        return id;
    }

    private static int? ReadInt(LuaValue value) => value.TryRead<double>(out var number) ? (int)number : null;
}

/// <summary>
/// Turns Lua functions and numbers into the engine's ability delegates, and the engine's arguments into Lua values.
/// </summary>
/// <remarks>Every engine delegate is synchronous today, so script calls from the engine go through InvokeSync.</remarks>
internal sealed class LuaAbilityDelegates(LuaFunctionInvoker invoker)
{
    /// <summary>A number becomes a constant <see cref="ValueFunc"/>. Null when absent.</summary>
    public ValueFunc? ToValueFunc(LuaValue value)
    {
        if (value.TryRead<double>(out var number))
        {
            var constant = (int)number;
            return (_, _, _, _, _, _) => constant;
        }

        // TODO: value as a function needs the ValueFunc arguments converted for Lua, like ToTargetFunc does.
        return value.Type == LuaValueType.Nil
            ? null
            : throw new NotSupportedException("An ability's 'value' must be a number for now.");
    }

    public TargetFunc ToTargetFunc(LuaFunction function) =>
        (self, targetCard, targetCharacter, targetPlayer, targetAbility) =>
            IsTruthy(invoker.InvokeSync(
                function,
                [
                    self.ToString(),
                    targetCard?.ToString() ?? LuaValue.Nil,

                    // TODO: Initialise.lua's Digivolve.Register calls target:IsColour(...) and target:IsLevel(...) on
                    // this argument, so it cannot be a plain id. It needs an object with those methods, backed by a
                    // colour/level query. I cannot see one on the character service: add it, then wrap the id here.
                    targetCharacter?.ToString() ?? LuaValue.Nil,

                    targetPlayer is { } player ? ((bool)player ? 1 : 0) : LuaValue.Nil,
                    targetAbility?.ToString() ?? LuaValue.Nil,
                ]));

    /// <summary>Lua truthiness: everything except nil and false is true.</summary>
    private static bool IsTruthy(LuaValue value) =>
        value.Type != LuaValueType.Nil && !(value.TryRead<bool>(out var flag) && !flag);
}

/// <summary>
/// Calls Lua functions from C#. Every call from the engine into a script goes through here.
/// </summary>
internal sealed class LuaFunctionInvoker(LuaState state)
{
    /// <summary>Calls a Lua function and returns its first result (nil if none).</summary>
    public async ValueTask<LuaValue> InvokeAsync(
        LuaFunction function,
        LuaValue[] args,
        CancellationToken cancellationToken)
    {
        // VERIFY: the README names this CallAsync(func, args).
        var results = await state.CallAsync(function, args, cancellationToken);
        return results.Length > 0 ? results[0] : LuaValue.Nil;
    }

    /// <summary>For the synchronous engine delegates. Throws if the script genuinely suspends.</summary>
    public LuaValue InvokeSync(LuaFunction function, LuaValue[] args)
    {
        var pending = InvokeAsync(function, args, CancellationToken.None);
        return pending.IsCompleted
            ? pending.GetAwaiter().GetResult()
            : throw new InvalidOperationException("A script suspended inside a synchronous engine delegate.");
    }
}

/// <summary>Runs an action when disposed, so a service's "current card" is always cleared, even on an error.</summary>
internal sealed class CallScope(Action onDispose) : IDisposable
{
    public void Dispose() => onDispose();
}