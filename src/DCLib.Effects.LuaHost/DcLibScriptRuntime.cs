namespace DCLib.Effects.LuaHost;

// `global::` is needed: inside this namespace a plain `using Lua;` resolves to DCLib.Effects.LuaHost, not the library.
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using Lua;
using Lua.Standard;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The main entry-point and orchestrator for Lua-scripted card abilities.
/// It only registers abilities with <see cref="IAbilityService"/>.
/// </summary>
/// <remarks>
/// The Lua constants (ABILITY_TYPE_*, LOCATION_*, ...) are defined by Initialise.lua, not here.
/// Every engine delegate is synchronous today, so script calls from the engine go through <see cref="InvokeSync"/>.
/// </remarks>
internal sealed class DcLibScriptRuntime
{
    private readonly Dictionary<string, LuaFunction> cardDefinitions = new();

    private IAbilityService? abilityService;
    private LuaState? lua;

    /// <summary>The card whose abilities are being registered, while its Card.Define function runs.</summary>
    private GameCardId? registeringCard;

    /// <summary>The card number of the script being loaded, which GetId() returns.</summary>
    private string? loadingCardNumber;

    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        abilityService = serviceProvider.GetRequiredService<IAbilityService>();

        lua = LuaState.Create();
        lua.OpenStandardLibraries();
        InstallApi(lua);

        return Task.CompletedTask;
    }

    public async Task LoadScriptsAsync(
        string initialiseScript,
        string[] individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        var state = lua ?? throw new InvalidOperationException($"Call {nameof(InitialiseAsync)} first.");

        // VERIFY: DoStringAsync(source, chunkName, ct).
        await state.DoStringAsync(initialiseScript, "Initialise", cancellationToken);

        for (var index = 0; index < individualCardScripts.Length; index++)
        {
            loadingCardNumber = CardNumberOfScript(index);
            try
            {
                await state.DoStringAsync(individualCardScripts[index], loadingCardNumber, cancellationToken);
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
        if (!cardDefinitions.TryGetValue(cardNumber, out var define))
        {
            return false;
        }

        registeringCard = card;
        try
        {
            await InvokeAsync(define, [], cancellationToken);
        }
        finally
        {
            registeringCard = null;
        }

        return true;
    }

    // TODO: GetId() needs the card number of the script being loaded, but individualCardScripts carries no names:
    // the tests pass only [agumonScript]. Change the contract so each script arrives with its card number (for
    // example a dictionary keyed by card number, or the file name), and return it here.
    private static string CardNumberOfScript(int index) =>
        throw new NotImplementedException("See the TODO on CardNumberOfScript.");

    private void InstallApi(LuaState state)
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

        var card = new LuaTable();
        card["Define"] = new LuaFunction((context, ct) =>
        {
            cardDefinitions[context.GetArgument<string>(0)] = context.GetArgument<LuaFunction>(1);
            return new(context.Return());
        });
        state.Environment["Card"] = card;

        var ability = new LuaTable();
        ability["Register"] = new LuaFunction((context, ct) =>
        {
            var handler = registeringCard
                ?? throw new InvalidOperationException("Ability.Register may only be called inside Card.Define.");

            var id = RegisterAbility(handler, context.GetArgument<LuaTable>(0));
            return new(context.Return(id.ToString()));
        });
        state.Environment["Ability"] = ability;
    }

    /// <summary>Creates the ability from the script's table, sets each property present, then registers it.</summary>
    private AbilityId RegisterAbility(GameCardId card, LuaTable spec)
    {
        var abilities = abilityService ?? throw new InvalidOperationException("Not initialised.");

        // ASSUMED: a printed ability has the card as both its source and its handler.
        var id = abilities.CreateAbility(card);

        abilities.SetAbilityType(
            id,
            (AbilityType)(ReadInt(spec["type"]) ?? throw new ArgumentException("An ability needs a 'type'.")));

        if (ReadInt(spec["modifier"]) is { } modifier)
        {
            abilities.SetAbilityTypeModifier(id, (AbilityTypeModifier)modifier);
        }

        if (ReadInt(spec["location"]) is { } location)
        {
            abilities.SetLocation(id, (Location)location);
        }

        if (ReadInt(spec["effect"]) is { } effect)
        {
            abilities.SetEffect(id, (AppliedEffect)effect);
        }

        // TODO: spec["timing"] (TIMING_YOURTURN in ST1-03.lua) is not applied. Ability.CategoryTiming exists but
        // IAbilityService has no setter for it. Add SetTiming(AbilityId, Timing) and call it here.

        if (ReadValue(spec["value"]) is { } value)
        {
            abilities.SetValue(id, value);
        }

        if (spec["target"].TryRead<LuaFunction>(out var target))
        {
            abilities.SetTarget(id, ToTargetFunc(target));
        }

        abilities.RegisterAbility(id, card);
        return id;
    }

    private static int? ReadInt(LuaValue value) => value.TryRead<double>(out var number) ? (int)number : null;

    /// <summary>A number becomes a constant ValueFunc.</summary>
    private static ValueFunc? ReadValue(LuaValue value)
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

    private TargetFunc ToTargetFunc(LuaFunction function) =>
        (self, targetCard, targetCharacter, targetPlayer, targetAbility) =>
            IsTruthy(InvokeSync(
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

    private static bool IsTruthy(LuaValue value) =>
        value.Type != LuaValueType.Nil && !(value.TryRead<bool>(out var flag) && !flag);

    /// <summary>Calls a Lua function and returns its first result (nil if none).</summary>
    private async ValueTask<LuaValue> InvokeAsync(
        LuaFunction function,
        LuaValue[] args,
        CancellationToken cancellationToken)
    {
        var state = lua ?? throw new InvalidOperationException("Not initialised.");

        // VERIFY: the README names this CallAsync(func, args).
        var results = await state.CallAsync(function, args, cancellationToken);
        return results.Length > 0 ? results[0] : LuaValue.Nil;
    }

    /// <summary>For the synchronous engine delegates. Throws if the script genuinely suspends.</summary>
    private LuaValue InvokeSync(LuaFunction function, LuaValue[] args)
    {
        var pending = InvokeAsync(function, args, CancellationToken.None);
        return pending.IsCompleted
            ? pending.GetAwaiter().GetResult()
            : throw new InvalidOperationException("A script suspended inside a synchronous engine delegate.");
    }
}