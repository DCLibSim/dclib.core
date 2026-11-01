namespace DCLib.Effects.LuaHost.Ability;

using Builder;
using Converters;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using NuLua;

public static partial class LuaAbility
{
    internal static LuaTableBuilder MapAbilityFunctions(
        this LuaTableBuilder builder,
        LuaFunctionInvoker invoker,
        NuLua.Lua54.Lua54State state,
        IServiceProvider serviceProvider,
        LuaTable functions) =>
        builder.CreateFunction<Register, Register.Spec>(
            "Register",
            invoker,
            state,
            serviceProvider,
            functions);

    internal sealed class Register(
        IAbilityService abilityService,
        LuaFunctionInvoker invoker,
        NuLua.Lua54.Lua54State state,
        IServiceProvider serviceProvider,
        LuaTable functions) : ILuaFunction<Register.Spec>
    {
        private int nextFunctionId;

        public Spec Decode(LuaFuncArguments args)
        {
            var table = args[0].Read<LuaTable>();
            return new Spec(
                LuaValueConverters.ReadAbilityHandler(table["source"]),
                LuaValueConverters.ReadAbilityHandler(table["handler"]),
                (AbilityType)(LuaValueConverters.ReadInt(table["type"])
                    ?? throw new ArgumentException("An ability needs a 'type'.")),
                LuaValueConverters.ReadInt(table["modifier"]),
                LuaValueConverters.ReadInt(table["location"]),
                LuaValueConverters.ReadInt(table["effect"]),
                table["value"],
                table["target"]);
        }

        public LuaValue Handle(Spec spec)
        {
            var id = abilityService.CreateAbility(spec.Source);
            abilityService.SetAbilityType(id, spec.Type);

            if (spec.Modifier is { } modifier)
            {
                abilityService.SetAbilityTypeModifier(id, (AbilityTypeModifier)modifier);
            }

            if (spec.Location is { } location)
            {
                abilityService.SetLocation(id, (Location)location);
            }

            if (spec.Effect is { } effect)
            {
                abilityService.SetEffect(id, (AppliedEffect)effect);
            }

            // TODO: apply timing after the public API adds the required setter.
            if (LuaAbilityConverters.ToValueFunc(spec.Value) is { } value)
            {
                abilityService.SetValue(id, value);
            }

            if (spec.Target.Type == LuaValueType.Function)
            {
                var functionId = ++nextFunctionId;
                functions[functionId] = spec.Target;
                abilityService.SetTarget(
                    id,
                    LuaAbilityConverters.ToTargetFunc(
                        () => functions[functionId].Read<LuaFunction>(),
                        invoker,
                        state,
                        serviceProvider));
            }

            abilityService.RegisterAbility(id, spec.Handler);
            return LuaValueConverters.ToLuaValue(id);
        }

        internal sealed record Spec(
            AbilityHandler Source,
            AbilityHandler Handler,
            AbilityType Type,
            int? Modifier,
            int? Location,
            int? Effect,
            LuaValue Value,
            LuaValue Target);
    }
}