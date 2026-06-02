namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Models;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using EntityServices;
using Repositories.AbilityRepository;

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
    private readonly IAbilityContextService abilityContextService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateService gameStateService;

    public ManualAbilityService(
        IAbilityContextService abilityContextService,
        IAbilityRepository abilityRepository,
        IGameStateService gameStateService)
    {
        this.abilityContextService = abilityContextService;
        this.abilityRepository = abilityRepository;
        this.gameStateService = gameStateService;
    }

    public IEnumerable<AbilityId> GetActiveManualAbilities(Player turnPlayer)
    {
        return abilityRepository.GetManualAbilities()
            // Make sure the ability belongs to the turn player
            .Where(ability => abilityContextService.GetHandlerPlayer(ability) == turnPlayer)
            // Make sure the ability's handler is in the correct location and the ability is active.
            .Where(abilityContextService.IsHandlerInLocation)
            // Make sure that the ability's condition to activate is satisfied.
            .Where(ability => abilityContextService.IsSatisfyCondition(ability))
            .Select(ability => ability.AbilityIdentifier);
    }
}