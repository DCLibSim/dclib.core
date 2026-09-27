namespace DCLib.Core.Rules.StateServices;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService;
using Abstractions.Types;
using FieldQueryUtilities;
using Models;
using Repositories.AbilityRepository;
using Services;
using DCLib.Core.Rules.Services.Ability;

internal sealed class QuickActivateService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityService abilityService;
    private readonly IGameMessageService gameMessageService;
    private readonly IQueryAbilityService queryAbilityService;

    public QuickActivateService(
        IAbilityRepository abilityRepository,
        IAbilityService abilityService,
        IGameMessageService gameMessageService,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityRepository = abilityRepository;
        this.abilityService = abilityService;
        this.gameMessageService = gameMessageService;
        this.queryAbilityService = queryAbilityService;
    }

    /// <summary>
    /// Asks the player to activate all abilities in the list in any order.
    /// </summary>
    /// <param name="player">The player choosing the order.</param>
    /// <param name="abilitiesToActivate">The abilities to try activating, the same ability may be passed in multiple times.</param>
    /// <param name="eventProperties">Event properties to pass into the event.</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<int> ActivateAbilities(Player player, IEnumerable<RegisteredAbility> abilitiesToActivate, EventProperties? eventProperties, CancellationToken cancellationToken = default)
    {
        if (abilitiesToActivate.Any(ability => ability.AbilityType is AbilityType.Digivolve or AbilityType.Continuous))
        {
            throw new InvalidOperationException("Digivolve and continuous abilities cannot be activated.");
        }

        if (!abilitiesToActivate.Any())
        {
            throw new InvalidOperationException("No abilities passed in to attempt activation.");
        }

        var activated = 0;
        var toComplete = abilitiesToActivate.ToDictionary(a => a.AbilityIdentifier);
        do
        {
            var abilityToActivate = toComplete.Count == 1
                ? abilitiesToActivate.Single().AbilityIdentifier
                : await gameMessageService.ChooseAbility(player, abilitiesToActivate.Select(a => a.AbilityIdentifier), cancellationToken: cancellationToken);
            if (abilityService.ActivateAbility(toComplete[abilityToActivate!.Value], eventProperties))
            {
                activated++;
            }

            toComplete.Remove(abilityToActivate.Value);
        } while (toComplete.Count > 0);

        return activated;
    }

    public async Task<bool> ActivateSingleAbilityFromOptions(Player player,
        IEnumerable<RegisteredAbility> abilitiesToActivate,
        EventProperties? eventProperties,
        bool cancellable = false,
        CancellationToken cancellationToken = default)
    {
        if (abilitiesToActivate.Any(ability => ability.AbilityType is AbilityType.Digivolve or AbilityType.Continuous))
        {
            throw new InvalidOperationException("Digivolve and continuous abilities cannot be activated.");
        }

        if (!abilitiesToActivate.Any())
        {
            throw new InvalidOperationException("No abilities passed in to attempt activation.");
        }

        var optionsMap = abilitiesToActivate.ToDictionary(a => a.AbilityIdentifier);
        var abilityToActivate = await gameMessageService.ChooseAbility(
            player: player,
            abilities: abilitiesToActivate.Select(a => a.AbilityIdentifier),
            cancellable: cancellable,
            cancellationToken: cancellationToken);
        if (abilityToActivate is null)
        {
            return false;
        }

        abilityService.ActivateAbility(optionsMap[abilityToActivate!.Value], eventProperties);
        return true;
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