namespace DCLib.Effects.LuaHost.Ability;

using Builder;
using Converters;
using DCLib.Core.Rules.Abstractions.Delegates;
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
        LuaValueWriter valueWriter,
        LuaAbilityConverters abilityConverters,
        LuaFunctionInvoker invoker,
        NuLua.Lua54.Lua54State state,
        IServiceProvider serviceProvider,
        LuaTable functions) : ILuaFunction<Register.Spec>
    {
        private int nextFunctionId;

        public Spec Decode(LuaFuncArguments args) =>
            LuaSpecDecoder.Decode<Spec>(
                args[0].Read<LuaTable>(),
                new LuaConversionContext(state, serviceProvider, invoker, functions));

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
            if (spec.Value is { } value)
            {
                abilityService.SetValue(id, value);
            }

            if (spec.Target.Type == LuaValueType.Function)
            {
                var functionId = ++nextFunctionId;
                functions[functionId] = spec.Target;
                abilityService.SetTarget(
                    id,
                    abilityConverters.ToTargetFunc(
                        () => functions[functionId].Read<LuaFunction>(),
                        invoker,
                        state,
                        serviceProvider));
            }

            abilityService.RegisterAbility(id, spec.Handler);
            return valueWriter.ToLuaValue(id);
        }

        internal sealed record Spec(
            [property: LuaConverter("source", typeof(LuaAbilityHandlerConverter))] AbilityHandler Source,
            [property: LuaConverter("handler", typeof(LuaAbilityHandlerConverter))] AbilityHandler Handler,
            [property: LuaConverter("type", typeof(LuaAbilityTypeConverter))] AbilityType Type,
            [property: LuaConverter("modifier", typeof(LuaIntConverter))] int? Modifier,
            [property: LuaConverter("location", typeof(LuaIntConverter))] int? Location,
            [property: LuaConverter("effect", typeof(LuaIntConverter))] int? Effect,
            [property: LuaConverter("value", typeof(LuaAbilityConverters))] ValueFunc? Value,
            [property: LuaConverter("target", typeof(LuaValuePassthroughConverter))] LuaValue Target);
    }
}