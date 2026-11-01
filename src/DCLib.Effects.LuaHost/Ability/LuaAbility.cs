namespace DCLib.Effects.LuaHost.Ability;

using Builder;
using Converters;
using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Types;
using Exceptions;
using NuLua;

internal static partial class LuaAbility
{
    public static LuaStateBuilder<TState> RegisterAbilityTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Ability")
            .CreateFunction<RegisterAbilityFunction, RegisterAbilityFunction.Request>("Register");
        return builder;
    }

    public sealed class RegisterAbilityFunction : ILuaFunction<RegisterAbilityFunction.Request>
    {
        private readonly IConverter<int> intConverter;
        private readonly IConverter<AbilityHandler> handlerConverter;
        private readonly IConverter<ValueFunc> valueConverter;

        public record RegisterAbilityTable(
            AbilityHandler Source,
            AbilityHandler? Handler,
            AbilityType Type,
            AbilityTypeModifier Modifier,
            Location Location,
            AppliedEffect Effect,
            Timing Timing,
            ValueFunc Value);
        
        public record Request(RegisterAbilityTable Table);

        public RegisterAbilityFunction(
            IConverter<int> intConverter,
            IConverter<AbilityHandler> handlerConverter,
            IConverter<ValueFunc> valueConverter)
        {
            this.intConverter = intConverter;
            this.handlerConverter = handlerConverter;
            this.valueConverter = valueConverter;
        }
        
        public Request Decode(LuaFuncArguments args)
        {
            if (!args[0].TryRead<LuaTable>(out var table))
            {
                throw new InvalidLuaDataTypeException<Request>(args[0]);
            }
            
            return new Request(new RegisterAbilityTable(
                Source: handlerConverter.ConvertToTarget(table["source"]),
                Handler: handlerConverter.ConvertToTarget(table["handler"]),
                Type: (AbilityType) intConverter.ConvertToTarget(table["type"]),
                Modifier: (AbilityTypeModifier) intConverter.ConvertToTarget(table["modifier"]),
                Location: (Location) intConverter.ConvertToTarget(table["location"]),
                Effect: (AppliedEffect) intConverter.ConvertToTarget(table["effect"]),
                Timing: (Timing) intConverter.ConvertToTarget(table["timing"]),
                Value: valueConverter.ConvertToTarget(table["value"]))
            );
        }

        public LuaValue Handle(Request request)
        {
            throw new NotImplementedException();
        }
    }
}