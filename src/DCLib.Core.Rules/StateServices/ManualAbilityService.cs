namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;

internal interface IManualAbilityService
{
    /// <summary>
    /// Gets all the manual ignition abilities a turn player can activate
    /// in an open game state.
    /// </summary>
    /// <param name="turnPlayer">The current player whose turn it is.</param>
    /// <returns>A list of abilities that can be activated by the player.</returns>
    public IEnumerable<RegisteredAbility> GetActiveManualAbilities(Player turnPlayer);

    public bool IsActive(RegisteredAbility ability);
}

internal sealed class ManualAbilityService : IManualAbilityService
{
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IAbilityRepository abilityRepository;
    public ManualAbilityService(
        IQueryAbilityService queryAbilityService,
        IAbilityRepository abilityRepository)
    {
        this.queryAbilityService = queryAbilityService;
        this.abilityRepository = abilityRepository;
    }

    public IEnumerable<RegisteredAbility> GetActiveManualAbilities(Player turnPlayer)
    {
        return abilityRepository.GetManualAbilities()
            // Make sure the ability belongs to the turn player
            .Where(ability => queryAbilityService.GetHandlerPlayer(ability) == turnPlayer)
            // Make sure the ability is active before proceeding.
            .Where(IsActive)
            // Make sure that the ability's activation count has not been reached.
            .Where(ability => !queryAbilityService.CheckActivationCountLimit(ability));
    }

    public bool IsActive(RegisteredAbility ability)
    {
        // Make sure the ability's handler is in the correct location and the ability is active.
        var handlerLocation = queryAbilityService.IsHandlerInLocation(ability);
        // Make sure that the ability's condition to activate is satisfied.
        var conditionSatisifed = queryAbilityService.IsSatisfyCondition(ability);
        return handlerLocation && conditionSatisifed;
    }
}