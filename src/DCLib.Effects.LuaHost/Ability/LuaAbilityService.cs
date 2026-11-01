namespace DCLib.Effects.LuaHost.Ability;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;
using NuLua.Lua54;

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

            var id = Register(args[0].Read<LuaTable>());
            s.Push(id.ToString());
            return 1;
        });
        state["Ability"] = ability;
    }

    /// <summary>Creates the ability from the script's table, sets each property present, then registers it.</summary>
    private AbilityId Register(LuaTable spec)
    {
        var source = ReadAbilityHandler(spec["source"]);
        var handler = ReadAbilityHandler(spec["handler"]);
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

    private static AbilityHandler ReadAbilityHandler(LuaValue value)
    {
        if (value.Type == LuaValueType.Nil)
        {
            throw new InvalidLuaDataTypeException<AbilityHandler>(value);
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