namespace DCLib.Effects.Lua;

// NOTE: inside namespace DCLib.Effects.Lua a plain `using Lua;` resolves to THIS namespace,
// not the Lua-CSharp library. `global::` is required.
using global::Lua;
using global::Lua.Standard;
using System.Text.RegularExpressions;
using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Types;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The main entry point and orchestrator for Lua-scripted card effects.
/// </summary>
/// <remarks>
/// <para>
/// <b>Library:</b> <c>LuaCSharp</c> (nuskey8/Lua-CSharp), a Lua 5.2 interpreter written in C#.
/// It is NOT CSharp.Lua (yanghuan), which compiles C# into Lua and runs in the opposite direction.
/// </para>
/// <para>
/// <b>Async:</b> a <see cref="LuaFunction"/> may be an <c>async</c> lambda. A script calls it like any other
/// function (<c>Duel.DeleteCharacters(x)</c>); the interpreter awaits the task underneath and the script
/// continues when it completes. The script never sees a Task.
/// </para>
/// <para>
/// <b>Today every engine delegate is synchronous</b> (<see cref="ConditionFunc"/>, <see cref="TargetFunc"/>,
/// <see cref="ValueFunc"/>, <see cref="OperationFunc"/>), so every script call from the engine goes through
/// <see cref="InvokeSync"/>. That works while the script finishes without genuinely suspending, and throws
/// if it does. When <see cref="OperationFunc"/> becomes <c>Task&lt;int&gt;</c> (see the interrupt-window design),
/// only the Operation lambda in <see cref="ReadOperation"/> changes to <see cref="InvokeAsync"/>.
/// Condition / Target / Value stay synchronous by design: they must have no side effects.
/// </para>
/// <para>
/// <b>Threading:</b> <see cref="LuaState"/> is not thread-safe. This matches the engine rule that everything
/// per game is strictly sequential. Use one runtime (one LuaState) per game.
/// </para>
/// <para>
/// <b>What scripts see:</b> ids are Guid strings, players are 0 or 1, enums (including flags) are plain integers,
/// and absent nullable arguments are nil. The constants (<c>ABILITY_TYPE_CONTINUOUS</c> and so on) are generated from
/// the C# enums, so Lua can never drift from the engine's numbering.
/// </para>
/// </remarks>
internal sealed class DCLibScriptRuntime
{
    /// <summary>Card number (e.g. "EX1-001") to the Lua function that registers that card's abilities.</summary>
    private readonly Dictionary<string, LuaFunction> _cardDefinitions = new(StringComparer.Ordinal);

    /// <summary>
    /// Handler of every ability this runtime registered, for <c>Util.IsHandler</c>.
    /// IAbilityService has no GetHandler, so this is our own record. See <see cref="IsHandler"/> for the limit.
    /// </summary>
    private readonly Dictionary<AbilityId, AbilityHandler> _handlers = new();

    /// <summary>
    /// First number given to a script-defined applied effect, far above every <see cref="AppliedEffect"/> member
    /// (the highest is 24). The engine must treat an undefined AppliedEffect as a no-op: it is only ever an
    /// ability's marker, read back by whichever script asks "is this affected by effect X?".
    /// </summary>
    private const int CustomEffectBase = 1000;

    /// <summary>Script-defined applied effect names to their numbers.</summary>
    private readonly Dictionary<string, int> _customEffects = new(StringComparer.Ordinal);

    private LuaState? _lua;
    private IAbilityService? _abilityService;

    /// <summary>The card whose script is running right now; <c>Ability.Register</c> attaches to it.</summary>
    private GameCardId? _registeringCard;

    /// <summary>
    /// Creates the Lua state, strips unsafe libraries and installs the API that scripts see.
    /// Call once per game, before <see cref="LoadScriptsAsync"/>.
    /// </summary>
    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        _abilityService = serviceProvider.GetRequiredService<IAbilityService>();

        var lua = LuaState.Create();
        lua.OpenStandardLibraries();

        // Card scripts are data, not trusted code. Remove file/OS/loader access.
        // (Stricter option later: open only the libraries you want, and supply a sandboxed LuaPlatform.)
        foreach (var unsafeGlobal in new[] { "io", "os", "debug", "dofile", "loadfile", "require", "package" })
        {
            lua.Environment[unsafeGlobal] = LuaValue.Nil;
        }

        InstallApi(lua);
        _lua = lua;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Runs the shared initialise script, then each card script. Card scripts only DEFINE cards
    /// (<c>Card.Define</c>); no ability exists until <see cref="RegisterCardAbilitiesAsync"/> runs for an instance.
    /// </summary>
    public async Task LoadScriptsAsync(
        string initialiseScript,
        string[] individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        var lua = _lua ?? throw new InvalidOperationException($"Call {nameof(InitialiseAsync)} first.");

        // VERIFY: DoStringAsync(source, chunkName, ct). The chunk name appears in script error messages.
        await lua.DoStringAsync(initialiseScript, "initialise", cancellationToken);

        for (var i = 0; i < individualCardScripts.Length; i++)
        {
            await lua.DoStringAsync(individualCardScripts[i], $"card-script[{i}]", cancellationToken);
        }
    }

    /// <summary>
    /// Registers the scripted abilities of one card instance. Call when a <see cref="GameCard"/> is created,
    /// the moment C# card setup would call <c>CreateAbility</c> today.
    /// </summary>
    /// <returns><c>false</c> if no script defines <paramref name="cardNumber"/> (the card has no scripted abilities).</returns>
    public async Task<bool> RegisterCardAbilitiesAsync(
        GameCardId card,
        string cardNumber,
        CancellationToken cancellationToken = default)
    {
        if (!_cardDefinitions.TryGetValue(cardNumber, out var define))
        {
            return false;
        }

        _registeringCard = card;
        try
        {
            await InvokeAsync(define, [], cancellationToken);
        }
        finally
        {
            _registeringCard = null;
        }

        return true;
    }

    // ---------------------------------------------------------------------------------------------
    // The API surface that Lua sees
    // ---------------------------------------------------------------------------------------------

    private void InstallApi(LuaState lua)
    {
        // YGOPro-style flat integer globals generated from the C# enums, e.g. ABILITY_TYPE_CONTINUOUS == 1,
        // LOCATION_BATTLE_AREA, EFFECT_UPDATE_DP. A typo is a nil global and the spec check rejects it.
        // Flags combine with bit32.bor(a, b) (Lua 5.2 has no | operator).
        ExportConstants<AbilityType>(lua, "ABILITY_TYPE_");
        ExportConstants<AbilityTypeModifier>(lua, "ABILITY_MODIFIER_");
        ExportConstants<AppliedEffect>(lua, "EFFECT_");
        ExportConstants<Location>(lua, "LOCATION_");
        ExportConstants<TriggerEvent>(lua, "EVENT_");
        ExportConstants<Reason>(lua, "REASON_");

        // Card.Define("EX1-001", function() ... end)
        var card = new LuaTable();
        card["Define"] = new LuaFunction((context, ct) =>
        {
            var number = context.GetArgument<string>(0);
            var register = context.GetArgument<LuaFunction>(1);
            _cardDefinitions[number] = register;
            return new(context.Return());
        });
        lua.Environment["Card"] = card;

        // Ability.Register({ ... })   (spec fields are documented on ReadSpec)
        var ability = new LuaTable();
        ability["Register"] = new LuaFunction((context, ct) =>
        {
            var handler = _registeringCard
                ?? throw new InvalidOperationException("Ability.Register may only be called inside a Card.Define function.");

            var spec = ReadSpec(context.GetArgument<LuaTable>(0));
            if (spec.Type is null)
            {
                throw new ArgumentException("Ability spec field 'type' is required.");
            }

            // Returns the ability id so a script can change the ability later with the Ability.Set* functions.
            return new(context.Return(ToLua(RegisterWithAbilityService(handler, spec))));
        });

        // After registration, changes are one property at a time, like YGOPro's e:SetValue(...):
        //   Ability.SetValue(id, 2000)
        // IAbilityService allows this by design. The value must not be nil.
        DefineSetter(ability, "SetType", v => NoChange with { Type = ReadEnum<AbilityType>(v, "type") });
        DefineSetter(ability, "SetModifier", v => NoChange with { Modifier = ReadEnum<AbilityTypeModifier>(v, "modifier") });
        DefineSetter(ability, "SetLocation", v => NoChange with { Location = ReadEnum<Location>(v, "location") });
        DefineSetter(ability, "SetEffect", v => NoChange with { Effect = ReadAppliedEffect(v) });
        DefineSetter(ability, "SetEvent", v => NoChange with { Events = ReadEvents(v) });
        DefineSetter(ability, "SetCondition", v => NoChange with { Condition = ReadCondition(v) });
        DefineSetter(ability, "SetTarget", v => NoChange with { Target = ReadTarget(v) });
        DefineSetter(ability, "SetValue", v => NoChange with { Value = ReadValue(v) });
        DefineSetter(ability, "SetOperation", v => NoChange with { Operation = ReadOperation(v) });
        lua.Environment["Ability"] = ability;

        // Util.IsHandler(self, targetCard, targetCharacter): the shared "is this candidate the ability's handler?"
        // check, for use in target functions. Pass the first three arguments of a target function straight through.
        var util = new LuaTable();
        util["IsHandler"] = new LuaFunction((context, ct) =>
        {
            context.GetArgument<LuaValue>(1).TryRead<string>(out var targetCard);
            context.GetArgument<LuaValue>(2).TryRead<string>(out var targetCharacter);
            return new(context.Return(IsHandler(context.GetArgument<string>(0), targetCard, targetCharacter)));
        });
        lua.Environment["Util"] = util;

        // Custom.Effect("Name") returns the integer for a script-defined applied effect, allocating it on first use.
        // The same name always gives the same number, so any script can look one up regardless of load order.
        // Declare them in initialise.lua (EFFECT_MY_THING = Custom.Effect("MyThing")) so numbering is deterministic.
        var custom = new LuaTable();
        custom["Effect"] = new LuaFunction((context, ct) =>
        {
            var name = context.GetArgument<string>(0);
            if (!_customEffects.TryGetValue(name, out var number))
            {
                number = CustomEffectBase + _customEffects.Count;
                _customEffects[name] = number;
            }

            return new(context.Return(number));
        });
        lua.Environment["Custom"] = custom;

        // ---- Future Public API functions look like this. This is the async point in practice: ----
        //
        //   duel["DeleteCharacters"] = new LuaFunction(async (context, ct) =>
        //   {
        //       var count = await moveZoneService.DeleteCharacters(targets, ct); // may open an interrupt window
        //       return context.Return(count);
        //   });
        //
        // and in Lua it is just:   local n = Duel.DeleteCharacters(targets)   -- no callback, no Task
    }

    /// <summary>Defines one Lua global per enum member: prefix + UPPER_SNAKE_CASE name, holding its integer value.</summary>
    private static void ExportConstants<TEnum>(LuaState lua, string prefix) where TEnum : struct, Enum
    {
        // By name, not GetValues: two members sharing a value would otherwise collapse into one name.
        foreach (var name in Enum.GetNames<TEnum>())
        {
            // Convert.ToDouble handles int and ulong (Reason) underlying types. Lua numbers are exact up to 2^53.
            lua.Environment[prefix + ToConstantName(name)] = Convert.ToDouble(Enum.Parse<TEnum>(name));
        }
    }

    /// <summary>"BattleArea" becomes "BATTLE_AREA".</summary>
    private static string ToConstantName(string pascalCase) =>
        Regex.Replace(pascalCase, "(?<=[a-z0-9])(?=[A-Z])", "_").ToUpperInvariant();

    /// <summary>
    /// True when the given candidate is the handler of an ability registered by this runtime.
    /// </summary>
    /// <remarks>
    /// LIMIT: only abilities registered through <see cref="RegisterWithAbilityService"/> are known. If the engine copies
    /// a printed ability onto a character (the <c>Character</c> / <c>Inherited</c> / <c>Link</c> modifiers), the copy has
    /// a new AbilityId and this throws rather than guessing. The clean fix is a read-only
    /// <c>AbilityHandler GetHandler(AbilityId)</c> on <see cref="IAbilityService"/>, replacing <see cref="_handlers"/>.
    /// </remarks>
    private bool IsHandler(string self, string? targetCard, string? targetCharacter)
    {
        var id = new AbilityId(Guid.Parse(self));
        if (!_handlers.TryGetValue(id, out var handler))
        {
            throw new InvalidOperationException(
                $"Util.IsHandler: ability {self} was not registered by this runtime, so its handler is unknown.");
        }

        return handler.Match(
            onCard: card => targetCard == card.ToString(),
            onCharacter: character => targetCharacter == character.ToString(),
            onPlayer: _ => false);
    }

    // ---------------------------------------------------------------------------------------------
    // Lua spec -> engine
    // ---------------------------------------------------------------------------------------------

    /// <summary>What a script passes to <c>Ability.Register</c>, already converted to engine types.</summary>
    private sealed record AbilitySpec(
        AbilityType? Type,
        AbilityTypeModifier? Modifier,
        Location? Location,
        AppliedEffect? Effect,
        IReadOnlyList<int>? Events,
        ConditionFunc? Condition,
        TargetFunc? Target,
        ValueFunc? Value,
        OperationFunc? Operation);

    /// <summary>A spec with nothing set. The Ability.Set* functions start from this and set exactly one field.</summary>
    private static readonly AbilitySpec NoChange = new(null, null, null, null, null, null, null, null, null);

    /// <summary>
    /// Defines <c>Ability.{name}(id, value)</c>: changes one property of an existing ability. It reuses the same
    /// readers as <c>Ability.Register</c>, so a value is checked identically in both places.
    /// </summary>
    private void DefineSetter(LuaTable table, string name, Func<LuaValue, AbilitySpec> change)
    {
        table[name] = new LuaFunction((context, ct) =>
        {
            var id = new AbilityId(Guid.Parse(context.GetArgument<string>(0)));
            var value = context.GetArgument<LuaValue>(1);
            if (value.Type == LuaValueType.Nil)
            {
                throw new ArgumentException($"Ability.{name}: the value cannot be nil.");
            }

            // A reader returns "nothing" for a value of the wrong kind (e.g. a number passed to SetTarget).
            // Record equality makes that case an empty change, which we report instead of silently skipping.
            var spec = change(value);
            if (spec == NoChange)
            {
                throw new ArgumentException($"Ability.{name}: unexpected kind of value.");
            }

            ApplySpec(id, spec);
            return new(context.Return());
        });
    }

    /// <summary>
    /// Spec fields. Every field is optional here; <c>Ability.Register</c> additionally requires <c>type</c>, and the
    /// engine's defaults apply to anything left out. After registration the same readers back the single-property
    /// <c>Ability.Set*</c> functions.
    /// <list type="bullet">
    /// <item><c>type</c>: a constant, e.g. <c>ABILITY_TYPE_CONTINUOUS</c>.</item>
    /// <item><c>effect</c>: a constant such as <c>EFFECT_UPDATE_DP</c>, or a script-defined one from <c>Custom.Effect</c>.</item>
    /// <item><c>event</c>: one event code or a list of them, e.g. <c>EVENT_DELETED</c> or
    /// <c>{ EVENT_DELETED, EVENT_CUSTOM + 7 }</c>. See <see cref="ReadEvents"/>.</item>
    /// <item><c>modifier</c>, <c>location</c>: a constant, or flags combined with <c>bit32.bor</c>,
    /// e.g. <c>bit32.bor(ABILITY_MODIFIER_CHARACTER, ABILITY_MODIFIER_FIELD)</c>.</item>
    /// <item><c>condition</c>, <c>target</c>, <c>operation</c>: functions taking the same arguments as the C# delegates.</item>
    /// <item><c>value</c>: a number, or a function with the <see cref="ValueFunc"/> arguments. C# normalises both.</item>
    /// </list>
    /// Checked here, at registration, so a bad spec fails when the card is registered, not mid-game.
    /// </summary>
    private AbilitySpec ReadSpec(LuaTable spec)
    {
        return new AbilitySpec(
            ReadEnum<AbilityType>(spec["type"], "type"),
            ReadEnum<AbilityTypeModifier>(spec["modifier"], "modifier"),
            ReadEnum<Location>(spec["location"], "location"),
            ReadAppliedEffect(spec["effect"]),
            ReadEvents(spec["event"]),
            ReadCondition(spec["condition"]),
            ReadTarget(spec["target"]),
            ReadValue(spec["value"]),
            ReadOperation(spec["operation"]));
    }

    /// <summary>
    /// <c>event</c> is one event code or a list: <c>event = EVENT_DELETED</c> or <c>event = { EVENT_DELETED, EVENT_PLAYED }</c>.
    /// A list rather than <c>bit32.bor</c>, because <c>Ability</c> is moving from a flags enum to a set of codes.
    /// A custom event is <c>EVENT_CUSTOM + n</c> for any integer n (a card's own id, say). It is never matched by
    /// flag, only by its exact code. Null when absent.
    /// </summary>
    private static IReadOnlyList<int>? ReadEvents(LuaValue value)
    {
        if (value.Type == LuaValueType.Nil)
        {
            return null;
        }

        if (value.TryRead<LuaTable>(out var list))
        {
            var codes = new List<int>();
            for (var i = 1; i <= list.ArrayLength; i++)
            {
                codes.Add(ToInt(list[i]));
            }

            return codes;
        }

        return [ToInt(value)];
    }

    /// <summary>
    /// THE SEAM for the planned change. <c>IAbilityService.SetEvent</c> takes a flags <see cref="TriggerEvent"/> today,
    /// which cannot represent EVENT_CUSTOM + n. When <c>Ability</c> holds a set of event codes, pass
    /// <paramref name="codes"/> straight through here and delete the conversion.
    /// </summary>
    private static TriggerEvent ToTriggerEvent(IReadOnlyList<int> codes)
    {
        var result = TriggerEvent.None;
        foreach (var code in codes)
        {
            // IsDefined on a flags enum matches only the named single members, so combined or unknown values fail.
            result |= Enum.IsDefined(typeof(TriggerEvent), code)
                ? (TriggerEvent)code
                : throw new NotSupportedException(
                    $"Event code {code} is not a TriggerEvent member. Custom events (EVENT_CUSTOM + n) need " +
                    "Ability to hold a set of event codes first.");
        }

        return result;
    }

    /// <summary>A built-in applied effect, or a script-defined one (see <see cref="CustomEffectBase"/>). Null when absent.</summary>
    private AppliedEffect? ReadAppliedEffect(LuaValue value)
    {
        if (value.TryRead<double>(out var number) && number == Math.Floor(number)
            && _customEffects.ContainsValue((int)number))
        {
            return (AppliedEffect)(int)number;
        }

        return ReadEnum<AppliedEffect>(value, "effect");
    }

    /// <summary>
    /// An enum from a Lua integer. Null when absent. Rejects anything that is not a defined value, or for a
    /// [Flags] enum anything with a bit that no member defines, so a wrong number fails at registration.
    /// </summary>
    private static TEnum? ReadEnum<TEnum>(LuaValue value, string field) where TEnum : struct, Enum
    {
        if (value.Type == LuaValueType.Nil)
        {
            return null;
        }

        if (!value.TryRead<double>(out var number) || number < 0 || number != Math.Floor(number))
        {
            throw new ArgumentException(
                $"Ability spec field '{field}' must be a {typeof(TEnum).Name} constant (a whole number).");
        }

        var bits = (ulong)number;
        var valid = typeof(TEnum).IsDefined(typeof(FlagsAttribute), false)
            ? (bits & ~AllDefinedBits<TEnum>()) == 0
            : Enum.IsDefined(typeof(TEnum), Enum.ToObject(typeof(TEnum), bits));

        return valid
            ? (TEnum)Enum.ToObject(typeof(TEnum), bits)
            : throw new ArgumentException($"Ability spec field '{field}': {number} is not a valid {typeof(TEnum).Name}.");
    }

    private static ulong AllDefinedBits<TEnum>() where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Aggregate(0UL, (all, member) => all | Convert.ToUInt64(member));

    private ConditionFunc? ReadCondition(LuaValue value)
    {
        if (!value.TryRead<LuaFunction>(out var function))
        {
            return null;
        }

        return (ability, user, targetCards, targetCharacters, targetPlayer, triggerEvent, reasonAbility, reasonPlayer) =>
            IsTruthy(InvokeSync(function,
            [
                ToLua(ability),
                ToLua(user),
                ToLuaArray(targetCards, ToLua),
                ToLuaArray(targetCharacters, ToLua),
                ToLua(targetPlayer),
                ToLua(triggerEvent),
                ToLua(reasonAbility),
                ToLua(reasonPlayer),
            ]));
    }

    /// <summary>
    /// Only needed to override the default. A Continuous ability without the Field modifier already targets its own
    /// handler, so scripts omit this for "This Digimon gets...". The script receives the same five arguments as
    /// <see cref="TargetFunc"/>; use <c>Util.IsHandler(self, card, character)</c> for the "is it me?" check.
    /// </summary>
    private TargetFunc? ReadTarget(LuaValue value)
    {
        if (!value.TryRead<LuaFunction>(out var function))
        {
            return null;
        }

        return (self, targetCard, targetCharacter, targetPlayer, targetAbility) =>
            IsTruthy(InvokeSync(function,
            [
                ToLua(self),
                ToLua(targetCard),
                ToLua(targetCharacter),
                ToLua(targetPlayer),
                ToLua(targetAbility),
            ]));
    }

    /// <summary>
    /// <c>value</c> may be a number (<c>value = 1000</c>) or a function. Either way the engine gets a
    /// <see cref="ValueFunc"/>. A number never touches Lua at evaluation time.
    /// </summary>
    private ValueFunc? ReadValue(LuaValue value)
    {
        if (value.TryRead<LuaFunction>(out var function))
        {
            return (self, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason) =>
                ToInt(InvokeSync(function,
                [
                    ToLua(self),
                    ToLua(targetCard),
                    ToLua(targetCharacter),
                    ToLua(targetPlayer),
                    ToLua(targetAbility),
                    ToLua(targetReason),
                ]));
        }

        if (value.TryRead<double>(out var number))
        {
            var constant = ToInt(number);
            return (_, _, _, _, _, _) => constant;
        }

        return value.Type == LuaValueType.Nil
            ? null
            : throw new ArgumentException("Ability spec field 'value' must be a number or a function.");
    }

    /// <summary>
    /// The script's return value becomes the operation's int (nil becomes 0).
    /// TODO: when <see cref="OperationFunc"/> becomes Task&lt;int&gt;, make this lambda async and call
    /// <see cref="InvokeAsync"/> so scripts can suspend on interrupt windows and player choices.
    /// </summary>
    private OperationFunc? ReadOperation(LuaValue value)
    {
        if (!value.TryRead<LuaFunction>(out var function))
        {
            return null;
        }

        return (ability, user, targetCards, targetCharacters, targetPlayer, reasonAbility, reasonPlayer) =>
        {
            var result = InvokeSync(function,
            [
                ToLua(ability),
                ToLua(user),
                ToLuaArray(targetCards, ToLua),
                ToLuaArray(targetCharacters, ToLua),
                ToLua(targetPlayer),
                ToLua(reasonAbility),
                ToLua(reasonPlayer),
            ]);

            return result.Type == LuaValueType.Nil ? 0 : ToInt(result);
        };
    }

    /// <summary>Creates the ability, applies the spec through the IAbilityService setters, then registers it.</summary>
    private AbilityId RegisterWithAbilityService(GameCardId card, AbilitySpec spec)
    {
        var abilities = _abilityService ?? throw new InvalidOperationException("Not initialised.");

        // ASSUMED: a printed ability has the card as both source and handler. CreateAbility takes the source,
        // RegisterAbility the handler; GameCardId converts implicitly to AbilityHandler.
        var id = abilities.CreateAbility(card);

        // Configure first, register last, so the engine never sees a half-built ability. The setters also work
        // after registration (that is what the Ability.Set* functions use), but order matters only for the first pass.
        ApplySpec(id, spec);

        abilities.RegisterAbility(id, card);
        _handlers[id] = card;
        return id;
    }

    /// <summary>Applies every field present in the spec to an ability, whether or not it is registered yet.</summary>
    private void ApplySpec(AbilityId id, AbilitySpec spec)
    {
        var abilities = _abilityService ?? throw new InvalidOperationException("Not initialised.");

        if (spec.Type is { } type) abilities.SetAbilityType(id, type);
        if (spec.Modifier is { } modifier) abilities.SetAbilityTypeModifier(id, modifier);
        if (spec.Location is { } location) abilities.SetLocation(id, location);
        if (spec.Effect is { } effect) abilities.SetEffect(id, effect);
        if (spec.Events is { } events) abilities.SetEvent(id, ToTriggerEvent(events));
        if (spec.Condition is { } condition) abilities.SetCondition(id, condition);
        if (spec.Target is { } target) abilities.SetTarget(id, target);
        if (spec.Value is { } value) abilities.SetValue(id, value);

        // spec.Operation is typed OperationFunc, so this binds to that overload and not the OperationAction one.
        if (spec.Operation is { } operation) abilities.SetOperation(id, operation);
    }

    // ---------------------------------------------------------------------------------------------
    // Calling Lua from C#. Every engine-to-script call goes through these two methods.
    // ---------------------------------------------------------------------------------------------

    /// <summary>Calls a Lua function and returns its first result (nil if none).</summary>
    private async ValueTask<LuaValue> InvokeAsync(
        LuaFunction function,
        LuaValue[] args,
        CancellationToken cancellationToken)
    {
        var lua = _lua ?? throw new InvalidOperationException("Not initialised.");

        // VERIFY against 0.5.x: README names this CallAsync(func, args). It re-enters the same LuaState when an
        // Operation triggers an interrupt that runs another script; test that nested case first.
        var results = await lua.CallAsync(function, args, cancellationToken);
        return results.Length > 0 ? results[0] : LuaValue.Nil;
    }

    /// <summary>
    /// Synchronous call for the synchronous engine delegates. Succeeds only if the script finishes without
    /// genuinely suspending, which is true for pure query scripts. Anything else is reported as a script bug.
    /// </summary>
    private LuaValue InvokeSync(LuaFunction function, LuaValue[] args)
    {
        var pending = InvokeAsync(function, args, CancellationToken.None);
        if (!pending.IsCompleted)
        {
            throw new InvalidOperationException(
                "A script suspended inside a synchronous engine delegate. Condition/Target/Value must be " +
                "side-effect-free queries, and Operation can only suspend once OperationFunc is Task-based.");
        }

        return pending.GetAwaiter().GetResult();
    }

    // ---------------------------------------------------------------------------------------------
    // Conversions between engine types and what scripts see
    // ---------------------------------------------------------------------------------------------

    private static LuaValue ToLua(GameCardId id) => id.ToString();

    private static LuaValue ToLua(GameCharacterId id) => id.ToString();

    private static LuaValue ToLua(AbilityId id) => id.ToString();

    private static LuaValue ToLua(Player player) => (bool)player ? 1 : 0;

    private static LuaValue ToLua(Reason reason) => Convert.ToDouble(reason);

    private static LuaValue ToLua(GameCardId? id) => id is { } value ? ToLua(value) : LuaValue.Nil;

    private static LuaValue ToLua(GameCharacterId? id) => id is { } value ? ToLua(value) : LuaValue.Nil;

    private static LuaValue ToLua(AbilityId? id) => id is { } value ? ToLua(value) : LuaValue.Nil;

    private static LuaValue ToLua(Player? player) => player is { } value ? ToLua(value) : LuaValue.Nil;

    private static LuaValue ToLua(TriggerEvent? triggerEvent) =>
        triggerEvent is { } value ? Convert.ToDouble(value) : LuaValue.Nil;

    /// <summary>A 1-indexed Lua array.</summary>
    private static LuaValue ToLuaArray<T>(IEnumerable<T> items, Func<T, LuaValue> convert)
    {
        var table = new LuaTable();
        var index = 1;
        foreach (var item in items)
        {
            table[index++] = convert(item);
        }

        return table;
    }

    /// <summary>Lua truthiness: everything except nil and false is true.</summary>
    private static bool IsTruthy(LuaValue value) =>
        value.Type != LuaValueType.Nil && !(value.TryRead<bool>(out var flag) && !flag);

    private static int ToInt(LuaValue value) =>
        value.TryRead<double>(out var number)
            ? ToInt(number)
            : throw new InvalidOperationException("A script returned a non-number where a whole number was expected.");

    /// <summary>DP, cost and similar are whole numbers; reject 1000.5 rather than silently truncating.</summary>
    private static int ToInt(double number) =>
        number == Math.Floor(number)
            ? (int)number
            : throw new ArgumentException($"{number} is not a whole number.");
}