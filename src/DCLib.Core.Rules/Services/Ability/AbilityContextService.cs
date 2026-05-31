namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Models;
using Repositories.AbilityRepository;
using Repositories.GameFieldRepository;

internal interface IAbilityContextService
{
    /// <summary>
    /// Gets the handler player of the ability, which is the player that is currently controlling the ability.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>The player that owns the ability.</returns>
    public Player GetHandlerPlayer(RegisteredAbility ability);
    
    /// <summary>
    /// Checks if the handler of the ability is in the correct location to activate the ability.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>If the handler of the ability is in the correct location.</returns>
    public bool IsHandlerInLocation(RegisteredAbility ability);
    
    /// <summary>
    /// Checks if the ability's condition is satisfied.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <param name="eventProperties">A set of event properties for an event that has just occurred.</param>
    /// <returns>If the ability satisfies its conditions.</returns>
    public bool IsSatisfyCondition(RegisteredAbility ability, EventProperties? eventProperties = null);
}

/// <summary>
/// An ability for checking only if an ability is active based on its condition, location condition.
/// As well as checking which player handles the ability based on the ability's handler.
/// It is for methods that are shared between all different ability types.
/// </summary>
internal sealed class AbilityContextService : IAbilityContextService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public AbilityContextService(
        IAbilityRepository abilityRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.abilityRepository = abilityRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public Player GetHandlerPlayer(RegisteredAbility ability)
    {
        ArgumentNullException.ThrowIfNull(ability);

        // Get the player that will handle the ability depending on what it's assigned to.
        return ability.Handler
            .Match(
                c => gameFieldRepository.GetCardController(c)!.Value,
                onCharacter: i => gameFieldRepository.GetCharacterController(i)!.Value,
                p => p);
    }

    public bool IsHandlerInLocation(RegisteredAbility ability)
    {
        return ability.Handler.Match(
            card => (gameFieldRepository.GetCardLocation(card) & ability.Location) > 0,
            character => (gameFieldRepository.GetCharacterLocation(character) & ability.Location) > 0,
            player => ability.Location is Location.AllZones or Location.Unknown
        );
    }

    public bool IsSatisfyCondition(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        // Checks that the condition is satisfied, or that there is no condition as part of the ability.
        return ability.Condition is null || ability.Condition(
            ability.AbilityIdentifier,
            GetHandlerPlayer(ability),
            eventProperties?.TargetCards ?? [],
            eventProperties?.TargetCharacters ?? [],
            eventProperties?.TargetPlayer,
            eventProperties?.TriggerEvent,
            eventProperties?.ReasonAbility,
            eventProperties?.ReasonPlayer);
    }
}