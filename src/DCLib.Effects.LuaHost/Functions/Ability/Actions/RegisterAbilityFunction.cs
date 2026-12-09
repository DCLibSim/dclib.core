namespace DCLib.Effects.LuaHost.Functions.Ability.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class RegisterAbilityFunction : ILuaFunction<RegisterAbilityFunction.RegisterAbilityTable>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<AbilityId> abilityIdLuaConverter;
    private readonly IAbilityService abilityService;
    private readonly CreateAbilityFunction createAbilityFunction;

    public record RegisterAbilityTable : CreateAbilityFunction.CreateAbilityTable
    {
        [LuaTableField("handler", Required = false)]
        public AbilityHandler? Handler { get; init; }
    }

    public RegisterAbilityFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<AbilityId> abilityIdLuaConverter,
        IAbilityService abilityService,
        CreateAbilityFunction createAbilityFunction)
    {
        this.argumentsReader = argumentsReader;
        this.abilityIdLuaConverter = abilityIdLuaConverter;
        this.abilityService = abilityService;
        this.createAbilityFunction = createAbilityFunction;
    }

    public RegisterAbilityTable Decode(LuaFuncArguments args)
    {
        if (!args[0].TryRead<LuaTable>(out var table))
        {
            throw new InvalidLuaDataTypeException<RegisterAbilityTable>(args[0]);
        }

        return argumentsReader.ReadTable<RegisterAbilityTable>(table);
    }

    public LuaValue Handle(RegisterAbilityTable request)
    {
        var abilityIdLua = createAbilityFunction.Handle(request);
        var abilityId = abilityIdLuaConverter.ConvertToEngine(abilityIdLua);
        abilityService.RegisterAbility(abilityId, request.Handler ?? request.Source);
        return abilityIdLuaConverter.ConvertToScript(abilityId);
    }
}
