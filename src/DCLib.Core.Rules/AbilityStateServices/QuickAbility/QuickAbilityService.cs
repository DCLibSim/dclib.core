namespace DCLib.Core.Rules.AbilityStateServices.QuickAbility;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;

internal sealed class QuickAbilityService : IQuickAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IQueryAbilityService queryAbilityService;

    public QuickAbilityService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityRepository = abilityRepository;
        this.queryAbilityService = queryAbilityService;
    }

    public IEnumerable<RegisteredAbility> GetCounterAbilities(Player defendingPlayer, EventProperties eventProperties)
    {
        return abilityRepository.GetCounterAbiilities()
            .Where(queryAbilityService.IsHandlerInLocation)
            .Where(ability => queryAbilityService.GetHandlerPlayer(ability) == defendingPlayer)
            .Where(ability => queryAbilityService.IsSatisfyCondition(ability, eventProperties));
    }

    public IEnumerable<RegisteredAbility> GetSecurityAbilitiesForCard(GameCardId gameCardId, EventProperties eventProperties)
    {
        return abilityRepository.GetSecurityAbilities()
            // Make sure the ability belongs to the card revealed in security.
            .Where(ability => queryAbilityService.GetHandler(ability)
                .Match(card => card == gameCardId,
                    _ => false,
                    _ => false))
            .Where(ability => queryAbilityService.IsSatisfyCondition(ability, eventProperties));
    }
}