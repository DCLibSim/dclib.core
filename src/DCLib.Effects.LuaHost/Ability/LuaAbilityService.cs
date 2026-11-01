namespace DCLib.Effects.LuaHost.Ability;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// The Ability table: turns a script's ability table into calls on <see cref="IAbilityService"/>.
/// </summary>
internal sealed class LuaAbilityService(IAbilityService abilityService, LuaAbilityDelegates delegates)
    : ILuaPublicService<Lua54State>
{
    private LuaTable? functions;
    private int nextFunctionId;

    public void Install(Lua54State state)
    {
        functions = state.CreateTable();
        var ability = state.CreateTable();
        ability["Register"] = state.CreateFunction((s, args) =>
        {
            var id = Register(args[0].Read<LuaTable>());
            s.Push(LuaValueConverters.ToLuaValue(id));
            return 1;
        });
        state["Ability"] = ability;
    }

    /// <summary>Creates the ability from the script's table, sets each property present, then registers it.</summary>
    private AbilityId Register(LuaTable spec)
    {
        var source = LuaValueConverters.ReadAbilityHandler(spec["source"]);
        var handler = LuaValueConverters.ReadAbilityHandler(spec["handler"]);
        var id = abilityService.CreateAbility(source);

        abilityService.SetAbilityType(
            id,
            (AbilityType)(LuaValueConverters.ReadInt(spec["type"]) ?? throw new ArgumentException("An ability needs a 'type'.")));

        if (LuaValueConverters.ReadInt(spec["modifier"]) is { } modifier)
        {
            abilityService.SetAbilityTypeModifier(id, (AbilityTypeModifier)modifier);
        }

        if (LuaValueConverters.ReadInt(spec["location"]) is { } location)
        {
            abilityService.SetLocation(id, (Location)location);
        }

        if (LuaValueConverters.ReadInt(spec["effect"]) is { } effect)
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
}