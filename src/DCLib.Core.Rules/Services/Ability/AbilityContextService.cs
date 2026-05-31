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
        if ((ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard) > 0)
        {
            return ability.Handler.Match<AbilityHandler>(
                onCharacter: character => character,
                onPlayer: player => player,
                onCard: card =>
                {
                    var character = characterRepository.GetCharacterFromCard(card)?.CharacterIdentifier;
                    if (character is not null)
                    {
                        return character.Value;
                    }

                    return card;

                });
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
        return handler.Match(
            onCard: card => (gameFieldRepository.GetCardLocation(card) & ability.Location & ~Location.Field) > 0,
            onPlayer: _ => ability.Location is Location.AllZones or Location.Unknown,
            onCharacter: CharacterMatchesLocation);
        
        bool CharacterMatchesLocation(GameCharacterId characterId)
        {
            // If the character is not in the correct location, simply return false.
            if ((gameFieldRepository.GetCharacterLocation(characterId) & ability.Location & Location.Field) == 0)
            {
                return false;
            }

            // If there is no ability type modifier, all of its conditions are fulfilled already.
            var characterFromCardModifier = ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard;
            if (characterFromCardModifier == AbilityTypeModifier.None)
            {
                return true;
            }
            
            // If there is an ability type modifier, check against the original ability handler to make sure it belongs to the character
            // in the correct location.
            var character = characterRepository.Get(characterId)
                            ?? throw new InvalidOperationException($"Could not find character '{characterId}' for ability '{ability.AbilityIdentifier}'.");

            // For all character from card modifiers, the original handler must be a card.
            var card = ability.Handler.Match<GameCardId?>(c => c, _ => null, _ => null);
            if (card is null)
            {
                return false;
            }

            // Verify the card is in the correct location in the context of the character.
            // ReSharper disable once SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            // As we have already filtered on specifically the AbilityTypeModifier.CharacterFromCard flags, we can be sure that the modifier is only one of the
            // character from card modifiers.
            return characterFromCardModifier switch
            {
                AbilityTypeModifier.Character => character.TopCard == card.Value,
                AbilityTypeModifier.Inherited => character.DigivolutionCards.Contains(card.Value),
                AbilityTypeModifier.Link => character.LinkedCards.Contains(card.Value),
                _ => throw new NotSupportedException($"Character from Card Modifier '{characterFromCardModifier}' is not implemented correctly."),
            };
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