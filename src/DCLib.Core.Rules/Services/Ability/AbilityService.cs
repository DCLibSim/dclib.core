namespace DCLib.Core.Rules.Services.Ability;

using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using FieldQueryUtilities;
using DCLib.Core.Rules.Services;
using Repositories.EffectFlagRepository.Models;
using StateServices;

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

     private Player? GetReasonPlayer(EventProperties eventProperties)
     {
         if (!eventProperties.ReasonAbility.HasValue)
         {
             return eventProperties.ReasonPlayer;
         }

         var ability = abilityRepository.GetRegisteredAbilityById(eventProperties.ReasonAbility.Value);
         if (ability is null)
         {
             // If the reason ability doesn't exist, return the reason player instead
             return eventProperties.ReasonPlayer;
         }

         return queryAbilityService.GetHandlerPlayer(ability);
     }
}
