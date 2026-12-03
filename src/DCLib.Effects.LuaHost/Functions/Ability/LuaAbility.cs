namespace DCLib.Effects.LuaHost.Functions.Ability;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal static partial class LuaAbility
{
    public static LuaStateBuilder<TState> RegisterAbilityTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Ability")
            .CreateFunction<RegisterAbilityFunction, RegisterAbilityFunction.Request>("Register")
            .CreateFunction<GetHandlerFunction, GetHandlerFunction.Request>("GetHandler")
            .CreateFunction<GetPropertiesFunction, GetPropertiesFunction.Request>("GetProperties")
            .CreateFunction<GetTriggerFunction, GetTriggerFunction.Request>("GetTrigger")
            .CreateFunction<IsKeywordFunction, IsKeywordFunction.Request>("IsKeyword")
            .CreateFunction<HasKeywordActionFunction, HasKeywordActionFunction.Request>("HasKeywordAction")
            .CreateFunction<HasTimingFunction, HasTimingFunction.Request>("HasTiming");
        return builder;
    }

    /// <summary>
    /// <c>ability:GetHandler()</c>: the card, character or player the ability is handled by, as <see cref="IAbilityService.GetHandler"/> reports it.
    /// </summary>
    public sealed class GetHandlerFunction : ILuaFunction<GetHandlerFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<AbilityHandler> handlerLuaConverter;
        private readonly IAbilityService abilityService;

        public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

        public GetHandlerFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<AbilityHandler> handlerLuaConverter,
            IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.handlerLuaConverter = handlerLuaConverter;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            abilityService.GetHandler(request.AbilityId) is { } handler
                ? handlerLuaConverter.ConvertToScript(handler)
                : LuaValue.Nil;
    }

    public sealed class RegisterAbilityFunction : ILuaFunction<RegisterAbilityFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<AbilityId> abilityIdLuaConverter;
        private readonly IAbilityService abilityService;

        public record RegisterAbilityTable(
            [LuaTableField("source")] AbilityHandler Source,
            [LuaTableField("handler", Required = false)] AbilityHandler? Handler,
            [LuaTableField("type", typeof(ILuaConverter<int>))] AbilityType Type,
            [LuaTableField("modifier", typeof(ILuaConverter<int>), Required = false)] AbilityTypeModifier? Modifier,
            [LuaTableField("location", typeof(ILuaConverter<int>), Required = false)] Location? Location,
            [LuaTableField("effect", typeof(ILuaConverter<int>), Required = false)] AppliedEffect Effect,
            [LuaTableField("value", Required = false)] ValueFunc? Value,
            [LuaTableField("target", Required = false)] TargetFunc? Target,
            [LuaTableField("trigger", typeof(ILuaConverter<int>), Required = false)] TriggerEvent? Trigger,
            [LuaTableField("activation", Required = false)] ConditionFunc? Activation,
            [LuaTableField("condition", Required = false)] ConditionFunc? Condition,
            [LuaTableField("mandatory_when", Required = false)] ConditionFunc? MandatoryWhen,
            [LuaTableField("operation", Required = false)] OperationFunc? Operation,
            [LuaTableField("range", Required = false)] TargetRange? TargetRange,
            [LuaTableField("reset", typeof(ILuaConverter<int>), Required = false)] ResetEvent? Reset,
            [LuaTableField("keyword", typeof(ILuaConverter<int>), Required = false)] AbilityKeyword? Keyword,
            [LuaTableField("keyword_action", typeof(ILuaConverter<int>), Required = false)] EffectKeyword? KeywordAction,
            [LuaTableField("timing", typeof(ILuaConverter<int>), Required = false)] Timing? Timing,
            [LuaTableField("reason_modifier", typeof(ILuaConverter<int>), Required = false)] Reason? ReasonModifier,
            [LuaTableField("properties", typeof(ILuaConverter<int>), Required = false)] AbilityProperty? Properties);
        
        public record Request(RegisterAbilityTable Table);

        public RegisterAbilityFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<AbilityId> abilityIdLuaConverter,
            IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityIdLuaConverter = abilityIdLuaConverter;
            this.abilityService = abilityService;
        }
        
        public Request Decode(LuaFuncArguments args)
        {
            if (!args[0].TryRead<LuaTable>(out var table))
            {
                throw new InvalidLuaDataTypeException<Request>(args[0]);
            }

            return new Request(argumentsReader.ReadTable<RegisterAbilityTable>(table));
        }

        public LuaValue Handle(Request request)
        {
            var abilityId = abilityService.CreateAbility(request.Table.Source);
            abilityService.SetAbilityType(abilityId, request.Table.Type);
            abilityService.SetEffect(abilityId, request.Table.Effect);

            if (request.Table.Modifier is { } modifier)
            {
                abilityService.SetAbilityTypeModifier(abilityId, modifier);
            }

            if (request.Table.Location is { } location)
            {
                abilityService.SetLocation(abilityId, location);
            }
            
            if (request.Table.Value is { } value)
            {
                abilityService.SetValue(abilityId, value);
            }

            if (request.Table.Target is { } target)
            {
                abilityService.SetTarget(abilityId, target);
            }

            if (request.Table.Trigger is { } trigger)
            {
                abilityService.SetEvent(abilityId, trigger);
            }

            if (request.Table.Activation is { } activation)
            {
                abilityService.SetActivation(abilityId, activation);
            }

            if (request.Table.Condition is { } condition)
            {
                abilityService.SetCondition(abilityId, condition);
            }

            if (request.Table.MandatoryWhen is { } mandatoryWhen)
            {
                abilityService.SetMandatoryWhen(abilityId, mandatoryWhen);
            }

            if (request.Table.Operation is { } operation)
            {
                abilityService.SetOperation(abilityId, operation);
            }
            
            if (request.Table.TargetRange is { } range)
            {
                abilityService.SetTargetLocation(abilityId, range.Owner, range.Opponent);
            }

            if (request.Table.Reset is { } reset)
            {
                abilityService.SetResetInformation(abilityId, reset);
            }

            if (request.Table.Keyword is { } keyword)
            {
                abilityService.SetKeyword(abilityId, keyword);
            }

            if (request.Table.KeywordAction is { } keywordAction)
            {
                abilityService.SetKeywordAction(abilityId, keywordAction);
            }

            if (request.Table.Timing is { } timing)
            {
                abilityService.SetTiming(abilityId, timing);
            }

            if (request.Table.ReasonModifier is { } reasonModifier)
            {
                abilityService.SetReasonModifier(abilityId, reasonModifier);
            }

            if (request.Table.Properties is { } properties)
            {
                abilityService.SetProperties(abilityId, properties);
            }

            abilityService.RegisterAbility(abilityId, request.Table.Handler ?? request.Table.Source);
            return abilityIdLuaConverter.ConvertToScript(abilityId);
        }
    }

    /// <summary>
    /// <c>ability:GetProperties()</c>: the ability's properties (<c>ABILITY_PROPERTY_*</c>, combined), which mark what kind of ability it is,
    /// for example <c>ABILITY_PROPERTY_SPECIAL_RULE</c> for a special rule of the card. Set with the <c>properties</c> field of <c>Ability.Register</c>.
    /// </summary>
    public sealed class GetPropertiesFunction : ILuaFunction<GetPropertiesFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IAbilityService abilityService;

        public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

        public GetPropertiesFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => LuaValue.FromNumber((int) abilityService.GetProperties(request.AbilityId));
    }

    /// <summary><c>ability:GetTrigger()</c>: the trigger event the ability is set to (<c>TRIGGER_*</c>).</summary>
    public sealed class GetTriggerFunction : ILuaFunction<GetTriggerFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IAbilityService abilityService;

        public record Request([LuaFuncArgument(0)] AbilityId AbilityId);

        public GetTriggerFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => LuaValue.FromNumber((int) abilityService.GetEvent(request.AbilityId));
    }

    /// <summary>
    /// <c>ability:IsKeyword(keyword)</c>: whether the ability <em>is</em> the keyword (for example <c>KEYWORD_BLOCKER</c>).
    /// An ability is one keyword, so this is an exact match. Custom keywords are matched the same way.
    /// </summary>
    public sealed class IsKeywordFunction : ILuaFunction<IsKeywordFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityId AbilityId,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] AbilityKeyword Keyword);

        public IsKeywordFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => abilityService.IsKeyword(request.AbilityId, request.Keyword);
    }

    /// <summary>
    /// <c>ability:HasKeywordAction(action)</c>: whether the ability <em>performs</em> every keyword action in <c>action</c>
    /// (for example <c>KEYWORD_ACTION_RECOVER | KEYWORD_ACTION_DRAW</c>). Custom keyword actions are bits the engine does not name.
    /// </summary>
    public sealed class HasKeywordActionFunction : ILuaFunction<HasKeywordActionFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityId AbilityId,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] EffectKeyword KeywordAction);

        public HasKeywordActionFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => abilityService.HasKeywordAction(request.AbilityId, request.KeywordAction);
    }

    /// <summary>
    /// <c>ability:HasTiming(timing)</c>: whether the ability has the timing (for example <c>TIMING_ALLTURNS</c>). An ability has one
    /// timing, so this is an exact match, and <c>TIMING_NONE</c> never matches. Custom timings are matched the same way.
    /// </summary>
    public sealed class HasTimingFunction : ILuaFunction<HasTimingFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityId AbilityId,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Timing Timing);

        public HasTimingFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => abilityService.HasTiming(request.AbilityId, request.Timing);
    }
}
