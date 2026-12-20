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

internal sealed class CreateAbilityFunction : ILuaFunction<CreateAbilityFunction.CreateAbilityTable>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<AbilityId> abilityIdLuaConverter;
    private readonly IAbilityService abilityService;

    public record CreateAbilityTable
    {
        [LuaTableField("source")]
        public AbilityHandler Source  { get; init; }

        [LuaTableField("type", typeof(ILuaConverter<int>))]
        public AbilityType Type  { get; init; }

        [LuaTableField("modifier", typeof(ILuaConverter<int>), Required = false)]
        public AbilityTypeModifier? Modifier  { get; init; }

        [LuaTableField("location", typeof(ILuaConverter<int>), Required = false)]
        public Location? Location  { get; init; }

        [LuaTableField("effect", typeof(ILuaConverter<int>), Required = false)]
        public AppliedEffect Effect  { get; init; }

        [LuaTableField("value", Required = false)]
        public ValueFunc? Value  { get; init; }

        [LuaTableField("target", Required = false)]
        public TargetFunc? Target  { get; init; }

        [LuaTableField("trigger", typeof(ILuaConverter<int>), Required = false)]
        public TriggerEvent? Trigger  { get; init; }

        [LuaTableField("activation", Required = false)]
        public ConditionFunc? Activation  { get; init; }

        [LuaTableField("condition", Required = false)]
        public ConditionFunc? Condition  { get; init; }

        [LuaTableField("mandatory_when", Required = false)]
        public ConditionFunc? MandatoryWhen  { get; init; }

        [LuaTableField("operation", Required = false)]
        public OperationFunc? Operation  { get; init; }

        [LuaTableField("targetRange", Required = false)]
        public TargetRange? TargetRange { get; init; }

        [LuaTableField("reset", typeof(ILuaConverter<int>), Required = false)]
        public ResetEvent? Reset  { get; init; }

        [LuaTableField("keyword", typeof(ILuaConverter<int>), Required = false)]
        public AbilityKeyword? Keyword  { get; init; }

        [LuaTableField("keyword_action", typeof(ILuaConverter<int>), Required = false)]
        public EffectKeyword? KeywordAction  { get; init; }

        [LuaTableField("timing", typeof(ILuaConverter<int>), Required = false)]
        public Timing? Timing  { get; init; }

        [LuaTableField("reason_modifier", typeof(ILuaConverter<int>), Required = false)]
        public Reason? ReasonModifier { get; init; }

        [LuaTableField("label_object", Required = false)]
        public LabelObject? LabelObject { get; init; }

        [LuaTableField("description", Required = false)]
        public StringIdentifier? Description { get; init; }

        [LuaTableField("effect_icon", typeof(ILuaConverter<int>), Required = false)]
        public EffectIcon? EffectIcon { get; init; }

        [LuaTableField("label", Required = false)]
        public int? Label { get; init; }

        [LuaTableField("reset_countdown", Required = false)]
        public int? ResetCountdown { get; init; }

        /// <summary>The activation count limit, <c>{ count = 1 }</c> for once per turn. See <c>LuaActivationCountLimitConverter</c>.</summary>
        [LuaTableField("count_limit", Required = false)]
        public ActivationCountLimit? CountLimit { get; init; }
    }

    public CreateAbilityFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<AbilityId> abilityIdLuaConverter,
        IAbilityService abilityService)
    {
        this.argumentsReader = argumentsReader;
        this.abilityIdLuaConverter = abilityIdLuaConverter;
        this.abilityService = abilityService;
    }

    public CreateAbilityTable Decode(LuaFuncArguments args)
    {
        if (!args[0].TryRead<LuaTable>(out var table))
        {
            throw new InvalidLuaDataTypeException<CreateAbilityTable>(args[0]);
        }

        return argumentsReader.ReadTable<CreateAbilityTable>(table);
    }

    public LuaValue Handle(CreateAbilityTable request)
    {
        var abilityId = abilityService.CreateAbility(request.Source);
        abilityService.SetAbilityType(abilityId, request.Type);
        abilityService.SetEffect(abilityId, request.Effect);

        if (request.Modifier is { } modifier)
        {
            abilityService.SetAbilityTypeModifier(abilityId, modifier);
        }

        if (request.Location is { } location)
        {
            abilityService.SetLocation(abilityId, location);
        }

        if (request.Value is { } value)
        {
            abilityService.SetValue(abilityId, value);
        }

        if (request.Target is { } target)
        {
            abilityService.SetTarget(abilityId, target);
        }

        if (request.Trigger is { } trigger)
        {
            abilityService.SetEvent(abilityId, trigger);
        }

        if (request.Activation is { } activation)
        {
            abilityService.SetActivation(abilityId, activation);
        }

        if (request.Condition is { } condition)
        {
            abilityService.SetCondition(abilityId, condition);
        }

        if (request.MandatoryWhen is { } mandatoryWhen)
        {
            abilityService.SetMandatoryWhen(abilityId, mandatoryWhen);
        }

        if (request.Operation is { } operation)
        {
            abilityService.SetOperation(abilityId, operation);
        }

        if (request.TargetRange is { } targetRange)
        {
            abilityService.SetTargetLocation(abilityId, targetRange.Owner, targetRange.Opponent);
        }

        if (request.Reset is { } reset)
        {
            abilityService.SetResetInformation(abilityId, reset, request.ResetCountdown ?? 0);
        }

        if (request.CountLimit is { } countLimit)
        {
            abilityService.SetActivationLimit(abilityId, countLimit);
        }

        if (request.Keyword is { } keyword)
        {
            abilityService.SetKeyword(abilityId, keyword);
        }

        if (request.KeywordAction is { } keywordAction)
        {
            abilityService.SetKeywordAction(abilityId, keywordAction);
        }

        if (request.Timing is { } timing)
        {
            abilityService.SetTiming(abilityId, timing);
        }

        if (request.ReasonModifier is { } reasonModifier)
        {
            abilityService.SetReasonModifier(abilityId, reasonModifier);
        }

        if (request.Description is { } description)
        {
            abilityService.SetDescription(abilityId, description);
        }

        if (request.EffectIcon is { } effectIcon)
        {
            abilityService.SetEffectIcon(abilityId, effectIcon);
        }

        if (request.Label is { } label)
        {
            abilityService.SetLabel(abilityId, label);
        }

        if (request.LabelObject is { } labelObject)
        {
            abilityService.SetLabelObject(abilityId, labelObject);
        }
        
        return abilityIdLuaConverter.ConvertToScript(abilityId);
    }
}
