namespace DCLib.Core.Rules.EntityServices;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;

internal interface IAbilityContextService
{
    /// <summary>
    /// Gets the actual handler of the ability, which isn't obfuscated by the ability type modifier.
    /// </summary>
    /// <param name="ability">The ability that has already been registered to the repository.</param>
    /// <returns>The actual handler of the ability with modifications applied based on the ability type modifier.</returns>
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

        // Check for a character from card ability type modifier.
        var characterFromCardModifier = ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard;
        if (characterFromCardModifier == 0)
        {
            // As there is no character from card ability type modifier, we can simply check the location of the handler based on its type.
            return handler.Match(
                onCard: c => (gameFieldRepository.GetCardLocation(c) & ability.Location & ~Location.Field) > 0,
                onPlayer: _ => ability.Location is Location.AllZones or Location.Unknown,
                onCharacter: CharacterMatchesLocation);
        }

        // For all character from card type modifiers, we need to make sure that the handler is actually a character, and that the original handler
        // is actually a card. If not, then the ability is not in the correct location regardless of the character from card modifier.
        if (handler.Value is not GameCharacterId characterId || ability.Handler.Value is not GameCardId cardId)
        {
            return false;
        }

        // Now check that the character is actually matching to the ability's location.
        if (!CharacterMatchesLocation(characterId))
        {
            return false;
        }

        // If there is a character from card ability type modifier, make sure that it's only fulfilled when the card is part of a character.
        var character = characterRepository.Get(characterId);
        return character is not null && characterFromCardModifier switch
        {
            AbilityTypeModifier.Character => character.TopCard == cardId,
            AbilityTypeModifier.Inherited => character.DigivolutionCards.Contains(cardId),
            AbilityTypeModifier.Link => character.LinkedCards.Contains(cardId),
            _ => throw new NotSupportedException($"Character from Card Modifier '{characterFromCardModifier}' is not implemented correctly."),
        };

        bool CharacterMatchesLocation(GameCharacterId gameCharacterId)
        {
            return (gameFieldRepository.GetCharacterLocation(gameCharacterId) & ability.Location & Location.Field) > 0;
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