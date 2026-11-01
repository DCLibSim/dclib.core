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
        private readonly ILuaConverter<int> intLuaConverter;
        private readonly ILuaConverter<AbilityHandler> handlerLuaConverter;
        private readonly ILuaConverter<ValueFunc> valueLuaConverter;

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
            ILuaConverter<int> intLuaConverter,
            ILuaConverter<AbilityHandler> handlerLuaConverter,
            ILuaConverter<ValueFunc> valueLuaConverter)
        {
            this.intLuaConverter = intLuaConverter;
            this.handlerLuaConverter = handlerLuaConverter;
            this.valueLuaConverter = valueLuaConverter;
        }
        
        public Request Decode(LuaFuncArguments args)
        {
            if (!args[0].TryRead<LuaTable>(out var table))
            {
                throw new InvalidLuaDataTypeException<Request>(args[0]);
            }
            
            return new Request(new RegisterAbilityTable(
                Source: handlerLuaConverter.ConvertToEngine(table["source"]),
                Handler: handlerLuaConverter.ConvertToEngine(table["handler"]),
                Type: (AbilityType) intLuaConverter.ConvertToEngine(table["type"]),
                Modifier: (AbilityTypeModifier) intLuaConverter.ConvertToEngine(table["modifier"]),
                Location: (Location) intLuaConverter.ConvertToEngine(table["location"]),
                Effect: (AppliedEffect) intLuaConverter.ConvertToEngine(table["effect"]),
                Timing: (Timing) intLuaConverter.ConvertToEngine(table["timing"]),
                Value: valueLuaConverter.ConvertToEngine(table["value"]))
            );
        }

        public LuaValue Handle(Request request)
        {
            throw new NotImplementedException();
        }
    }
}