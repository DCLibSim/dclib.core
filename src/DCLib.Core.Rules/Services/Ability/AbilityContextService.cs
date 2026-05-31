namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Models;
using Repositories.AbilityRepository;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;

internal interface IAbilityContextService
{
    /// <summary>
    /// Gets the actual handler of the ability, which isn't obfuscated by the ability type modifier.
    /// </summary>
    /// <param name="ability">The ability that has already been registered to the repository.</param>
    /// <returns>The actual handler of the ability with modfications applied based on the ability type modifier.</returns>
    public AbilityHandler GetHandler(RegisteredAbility ability);
    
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
    private readonly IGameCharacterRepository characterRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public AbilityContextService(
        IAbilityRepository abilityRepository,
        IGameCharacterRepository characterRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.abilityRepository = abilityRepository;
        this.characterRepository = characterRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public AbilityHandler GetHandler(RegisteredAbility ability)
    {
        // If the ability has an instance, inherited, or link modifier, we need to get the character that is handling the ability instead of the card.
        // As it's actually an original ability registered to the card, that needs to be treated as if it was registered to the character.
        if ((ability.AbilityTypeModifier & (AbilityTypeModifier.CharacterFromCard)) > 0)
        {
            return ability.Handler.Match<AbilityHandler>(
                card => characterRepository.GetCharacterFromCard(card)!.CharacterIdentifier,
                character => character,
                player => player);
        }

        return ability.Handler;
    }

    public Player GetHandlerPlayer(RegisteredAbility ability)
    {
        ArgumentNullException.ThrowIfNull(ability);

        // Use the public GetHandler method to make sure we're getting the correct handler, based on the ability type modifier.
        // Get the player that controls the handler, whether it's a card or character, and return it.
        return GetHandler(ability)
            .Match(
                c => gameFieldRepository.GetCardController(c)!.Value,
                onCharacter: i => gameFieldRepository.GetCharacterController(i)!.Value,
                p => p);
    }

    public bool IsHandlerInLocation(RegisteredAbility ability)
    {
        // Use the public GetHandler method to make sure we're getting the correct handler, based on the ability type modifier.
        var handler = GetHandler(ability);

        // If the ability handler is a character or player, then we simply use the same logic for returning a boolean based on the location information.
        switch (handler.Value)
        {
            case GameCharacterId character:
                return CharacterMatchesLocation(character);
            case Player:
                return ability.Location is Location.AllZones or Location.Unknown;
        }

        // An ability handler must be either a character, player or card, so if it's not a card at this point, it's an unimplemented error.
        // Cards have different rules depending on the ability type modifier for checking location.
        if (handler.Value is not GameCardId card)
        {
            throw new NotImplementedException($"Unknown handler type {handler.GetType()} for ability {ability.AbilityIdentifier}.");
        }
        
        // If the ability has a type modifier of instance, it must be the top card of the stack of the character, so we need to check that as well.
        // As these modifiers are exclusive, it must match exactly otherwise we return false because the ability is invalid.
        var characterFromCard = characterRepository.GetCharacterFromCard(card);
        return (ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard) switch
        {
            // An ability with the instance modifier must be the top card of the character's stack, and the character must be in the correct location.
            AbilityTypeModifier.Character => characterFromCard is not null && characterFromCard.TopCard == card
                                                                           && CharacterMatchesLocation(characterFromCard.CharacterIdentifier),
            // An ability with the inherited modifier must be a digivolution card of its designated stack, and the character must be in the correct location.
            AbilityTypeModifier.Inherited => characterFromCard is not null && characterFromCard.DigivolutionCards.Contains(card)
                                                                           && CharacterMatchesLocation(characterFromCard.CharacterIdentifier),
            // An ability with the link modifier must be a linked card of its designated stack, and the character must be in the correct location.
            AbilityTypeModifier.Link => characterFromCard is not null && characterFromCard.LinkedCards.Contains(card)
                                                                      && CharacterMatchesLocation(characterFromCard.CharacterIdentifier),
            _ => (gameFieldRepository.GetCardLocation(card) & ability.Location) > 0
        };

        bool CharacterMatchesLocation(GameCharacterId characterId)
        {
            return (gameFieldRepository.GetCharacterLocation(characterId) & ability.Location) > 0;
        }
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