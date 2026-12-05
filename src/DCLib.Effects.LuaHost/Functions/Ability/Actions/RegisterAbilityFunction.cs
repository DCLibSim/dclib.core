namespace DCLib.Effects.LuaHost.Functions.Ability.Actions;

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

internal sealed class RegisterAbilityFunction : ILuaFunction<RegisterAbilityFunction.Request>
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
        [LuaTableField("targetRange", Required = false)] TargetRange? TargetRange,
        [LuaTableField("reset", typeof(ILuaConverter<int>), Required = false)] ResetEvent? Reset,
        [LuaTableField("keyword", typeof(ILuaConverter<int>), Required = false)] AbilityKeyword? Keyword,
        [LuaTableField("keyword_action", typeof(ILuaConverter<int>), Required = false)] EffectKeyword? KeywordAction,
        [LuaTableField("timing", typeof(ILuaConverter<int>), Required = false)] Timing? Timing,
        [LuaTableField("reason_modifier", typeof(ILuaConverter<int>), Required = false)] Reason? ReasonModifier);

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

        abilityService.RegisterAbility(abilityId, request.Table.Handler ?? request.Table.Source);
        return abilityIdLuaConverter.ConvertToScript(abilityId);
    }
}
