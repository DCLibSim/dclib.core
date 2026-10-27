namespace DCLib.Core.Rules.Services.Ability;

using AbilityStateServices.AppliedEffect;
using BaseQueryServices.Abilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;

internal sealed partial class AbilityService : IAbilityService
{
    private readonly IAbilityRepository abilityRepository;

    private readonly IAppliedEffectService appliedEffectService;
    
    private readonly IQueryAbilityService queryAbilityService;

    private readonly IGameCharacterRepository gameCharacterRepository;
    
    private readonly IGameCardRepository gameCardRepository;

    /// <summary>
    /// An ordered list of abilities that tell us what abilities are still pending resolution,
    /// and are mid-activation.
    /// </summary>
    private readonly LinkedList<RegisteredAbility> activatingEffects = new();

    public AbilityService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService queryAbilityService,
        IGameCharacterRepository gameCharacterRepository,
        IGameCardRepository gameCardRepository,
        IAppliedEffectService appliedEffectService)
    {
        this.abilityRepository = abilityRepository;
        this.queryAbilityService = queryAbilityService;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameCardRepository = gameCardRepository;
        this.appliedEffectService = appliedEffectService;
    }
}
