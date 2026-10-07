namespace DCLib.Core.Rules.Services.Procedures;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using Models;
using QueryServices.Abilities;
using QueryServices.Field;
using Repositories.AbilityRepository;
using StateServices;

/// <summary>
/// A service for setting up manual actions that can be performed against a Character (Digimon/Tamer) and a Card.
/// Often used for Digivolving, Linking, and Using an Option.
/// </summary>
internal sealed class ProcedureService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly QueryFieldService queryFieldService;

    public ProcedureService(
        IAbilityRepository abilityRepository,
        IAppliedEffectService appliedEffectService,
        IQueryAbilityService queryAbilityService,
        QueryFieldService queryFieldService)
    {
        this.abilityRepository = abilityRepository;
        this.appliedEffectService = appliedEffectService;
        this.queryAbilityService = queryAbilityService;
        this.queryFieldService = queryFieldService;
    }
    
    public IEnumerable<ProcedureCardAction> GetAvailableProcedures()
    {
        return abilityRepository.GetProcedureAbilities()
            .Where(ability => IsActive(ability))
            .SelectMany(ability => ability.Target);
    }

    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        // If the ability is not a procedure-type ability, or is not registered to a card. It is not considered active.
        if (ability.AbilityType is not AbilityType.Procedure || !ability.Handler.IsCard)
        {
            return false;
        }

        var isHandlerLocation = queryAbilityService.IsHandlerInLocation(ability);
        var isSatisfyCondition = queryAbilityService.IsSatisfyCondition(ability, eventProperties);
        return isHandlerLocation && isSatisfyCondition;
    }
}