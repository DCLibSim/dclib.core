namespace DCLib.Effects.LuaHost.Ability;

using Builder;
using Converters.TypeConverters;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Models;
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
        private readonly ILuaConverter<TargetFunc> targetLuaConverter;
        private readonly ILuaConverter<AbilityId> abilityIdLuaConverter;
        private readonly IAbilityService abilityService;

        public record RegisterAbilityTable(
            AbilityHandler Source,
            AbilityHandler? Handler,
            AbilityType Type,
            AbilityTypeModifier Modifier,
            Location Location,
            AppliedEffect Effect,
            ValueFunc Value,
            TargetFunc? Target);
        
        public record Request(RegisterAbilityTable Table);

        public RegisterAbilityFunction(
            ILuaConverter<int> intLuaConverter,
            ILuaConverter<AbilityHandler> handlerLuaConverter,
            ILuaConverter<ValueFunc> valueLuaConverter,
            ILuaConverter<TargetFunc> targetLuaConverter,
            ILuaConverter<AbilityId> abilityIdLuaConverter,
            IAbilityService abilityService)
        {
            this.intLuaConverter = intLuaConverter;
            this.handlerLuaConverter = handlerLuaConverter;
            this.valueLuaConverter = valueLuaConverter;
            this.targetLuaConverter = targetLuaConverter;
            this.abilityIdLuaConverter = abilityIdLuaConverter;
            this.abilityService = abilityService;
        }
        
        public Request Decode(LuaFuncArguments args)
        {
            if (!args[0].TryRead<LuaTable>(out var table))
            {
                throw new InvalidLuaDataTypeException<Request>(args[0]);
            }

            return new Request(new RegisterAbilityTable(
                Source: handlerLuaConverter.ConvertToEngine(table["source"]),
                Handler: table["handler"].Type is LuaValueType.Nil
                    ? null
                    : handlerLuaConverter.ConvertToEngine(table["handler"]),
                Type: (AbilityType) intLuaConverter.ConvertToEngine(table["type"]),
                Modifier: (AbilityTypeModifier) intLuaConverter.ConvertToEngine(table["modifier"]),
                Location: (Location) intLuaConverter.ConvertToEngine(table["location"]),
                Effect: table["effect"].Type is LuaValueType.Nil
                    ? AppliedEffect.None
                    : (AppliedEffect) intLuaConverter.ConvertToEngine(table["effect"]),
                Value: valueLuaConverter.ConvertToEngine(table["value"]),
                Target: table["target"].Type is LuaValueType.Nil
                    ? null
                    : targetLuaConverter.ConvertToEngine(table["target"]))
            );
        }

        public LuaValue Handle(Request request)
        {
            var abilityId = abilityService.CreateAbility(request.Table.Source);
            abilityService.SetAbilityType(abilityId, request.Table.Type);
            abilityService.SetAbilityTypeModifier(abilityId, request.Table.Modifier);
            abilityService.SetLocation(abilityId, request.Table.Location);
            abilityService.SetEffect(abilityId, request.Table.Effect);
            abilityService.SetValue(abilityId, request.Table.Value);
            if (request.Table.Target is { } target)
            {
                abilityService.SetTarget(abilityId, target);
            }

            abilityService.RegisterAbility(abilityId, request.Table.Handler ?? request.Table.Source);
            return abilityIdLuaConverter.ConvertToScript(abilityId);
        }
    }
}