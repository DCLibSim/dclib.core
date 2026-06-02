namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Repositories.AbilityRepository;

internal interface IManualAbilityService
{
    /// <summary>
    /// Gets all the manual ignition abilities a turn player can activate
    /// in an open game state.
    /// </summary>
    /// <param name="turnPlayer">The current player whose turn it is.</param>
    /// <returns>A list of abilities that can be activated by the player.</returns>
    public IEnumerable<AbilityId> GetActiveManualAbilities(Player turnPlayer);
}

internal sealed class ManualAbilityService : IManualAbilityService
{
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateService gameStateService;

    public ManualAbilityService(
        IQueryAbilityService queryAbilityService,
        IAbilityRepository abilityRepository,
        IGameStateService gameStateService)
    {
        this.queryAbilityService = queryAbilityService;
        this.abilityRepository = abilityRepository;
        this.gameStateService = gameStateService;
    }

    public IEnumerable<AbilityId> GetActiveManualAbilities(Player turnPlayer)
    {
        return abilityRepository.GetManualAbilities()
            // Make sure the ability belongs to the turn player
            .Where(ability => queryAbilityService.GetHandlerPlayer(ability) == turnPlayer)
            // Make sure the ability's handler is in the correct location and the ability is active.
            .Where(queryAbilityService.IsHandlerInLocation)
            // Make sure that the ability's condition to activate is satisfied.
            .Where(ability => queryAbilityService.IsSatisfyCondition(ability))
            .Select(ability => ability.AbilityIdentifier);
    }
}