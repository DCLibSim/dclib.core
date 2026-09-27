namespace DCLib.Core.Rules.StateServices;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using FieldQueryUtilities;
using Models;
using Repositories.AbilityRepository;
using Repositories.GameStateChangeTracker;

/// <summary>
/// A service for specifically refreshing and registering new abilities at a continuous timing.
/// It only operates for <see cref="AbilityType.Continuous"/> abilities of the <see cref="AppliedEffect."/>
/// </summary>
internal sealed class GrantAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateChangeTracker gameStateChangeTracker;
    private readonly IQueryAbilityService abilityService;

    private int gameStateVersionCache = 0;
    
    public GrantAbilityService(
        IAbilityRepository abilityRepository,
        IGameStateChangeTracker gameStateChangeTracker,
        IQueryAbilityService abilityService)
    {
        this.abilityRepository = abilityRepository;
        this.gameStateChangeTracker = gameStateChangeTracker;
        this.abilityService = abilityService;
    }
    
    public bool IsSourceActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        // Checks that the source ability that is doing the copying or granting is active.
        return ability.AbilityType is AbilityType.Continuous && abilityService.IsHandlerInLocation(ability) && abilityService.IsSatisfyCondition(ability, eventProperties);
    }
    
    public void RefreshGrantedAbilities()
    {
        if (gameStateVersionCache >= gameStateChangeTracker.Version)
        {
            // As the game state has not updated, we do not need to update the applied effects.
            return;
        }

        var activeContinuousAbilities = GetActiveRegisteredAbilities();
        var activeCopyAbilities = activeContinuousAbilities
            .Where(ability => ability.Effect is AppliedEffect.DuplicateAsStackAbility);
        var activeGrantAbilities = activeContinuousAbilities
            .Where(ability => ability.Effect is AppliedEffect.GrantAbilities);
        
        
    }
    
    private IEnumerable<RegisteredAbility> GetActiveRegisteredAbilities(EventProperties? eventProperties = null)
    {
        return abilityRepository.GetContinuousAbilities()
            .Where(ability => IsSourceActive(ability, eventProperties)) ;
    }
}