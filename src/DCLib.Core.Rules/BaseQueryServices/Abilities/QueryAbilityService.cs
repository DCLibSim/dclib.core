namespace DCLib.Core.Rules.BaseQueryServices.Abilities;

using Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.EffectFlagRepository.Models;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using Repositories.GameCardRepository;

/// <summary>
/// An ability for checking only if an ability is active based on its condition, location condition.
/// As well as checking which player handles the ability based on the ability's handler.
/// It is for methods that are shared between all different ability types.
/// </summary>
internal sealed class QueryAbilityService : IQueryAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameCharacterRepository characterRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public QueryAbilityService(
        IAbilityRepository abilityRepository,
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository characterRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.abilityRepository = abilityRepository;
        this.gameCardRepository = gameCardRepository;
        this.characterRepository = characterRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public bool CheckActivationCountLimit(RegisteredAbility ability)
    {
        if (ability.ActivationLimit is null)
        {
            return false;
        }

        var activationCountInformation = GetAbilityActivationCountInformation(ability);
        if (activationCountInformation.HandlerGroup is not null)
        {
            return abilityRepository.CheckHandlerActivationCount(activationCountInformation.HandlerGroup) >= activationCountInformation.Count;
        }
        else if (activationCountInformation.GlobalGroup is not null)
        {
            return abilityRepository.CheckGlobalActivationCount(activationCountInformation.GlobalGroup) >= activationCountInformation.Count;
        }

        return false;
    }
    
    public (HandlerEffectGroup? HandlerGroup, GlobalEffectGroup? GlobalGroup, int Count, ResetEvent ResetEvent) GetAbilityActivationCountInformation(RegisteredAbility ability)
    {
        if (ability.ActivationLimit is null)
        {
            return ability.AbilityType switch
            {
                _ => (HandlerGroup: null, GlobalGroup: null, Count: 0, ResetEvent: ResetEvent.None)
            };
        }

        if (!string.IsNullOrWhiteSpace(value: ability.ActivationLimit.SetId))
        {
            return (
                HandlerGroup: null,
                GlobalGroup: new(SetId: ability.ActivationLimit.SetId, Group: ability.ActivationLimit.Group),
                Count: (int) ability.ActivationLimit.Count,
                ResetEvent: GetResetEvent(resetType: ability.ActivationLimit.ResetType));
        }

        return (
            // The activation count is tracked directly against the card rather than the character, so we directly use the ability handler rather than inferring it
            // from the ability context service based on the ability type modifier.
            HandlerGroup: new HandlerEffectGroup(ability.Handler, ability.ActivationLimit.Group),
            GlobalGroup: null,
            Count: (int) ability.ActivationLimit.Count,
            ResetEvent: GetResetEvent(resetType: ability.ActivationLimit.ResetType) | ResetEvent.LeaveZone);

        static ResetEvent GetResetEvent(AbilityCountResetType resetType)
        {
            return resetType switch
            {
                AbilityCountResetType.Turn => ResetEvent.TurnEnd,
                AbilityCountResetType.Game => ResetEvent.LeaveZone,
                AbilityCountResetType.ImmediateTriggerResolved => ResetEvent.ImmediateTriggerEnd,
                AbilityCountResetType.TriggerResolved => ResetEvent.StackResolved,
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(resetType), actualValue: resetType, message: null)
            };
        }
    }

    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToHandler(AbilityHandler handler, AbilityType? type = null)
    {
        if (!handler.IsCharacter)
        {
            return abilityRepository.GetAbilitiesRegisteredToOriginalHandler(handler, type);
        }

        var character = characterRepository.Get(handler.AsCharacter);
        var additionalAbilities = character?.AllCards
            .SelectMany(c => abilityRepository.GetAbilitiesRegisteredToOriginalHandler(c))
            .Where(a => GetHandler(a) == handler)
                ?? [];
            
        return [..additionalAbilities, ..abilityRepository.GetAbilitiesRegisteredToOriginalHandler(handler, type)];
    }
    
    public IEnumerable<RegisteredAbility> GetAbilitiesForHandlerWithKeyword(AbilityHandler handler, AbilityKeyword keyword) =>
        GetAbilitiesRegisteredToHandler(handler).Where(ability => IsKeyword(ability, keyword));

    public IEnumerable<RegisteredAbility> GetAbilitiesForHandlerWithKeywordAction(AbilityHandler handler, EffectKeyword keywordAction) =>
        GetAbilitiesRegisteredToHandler(handler).Where(ability => HasKeywordAction(ability, keywordAction));

    public bool IsKeyword(Ability ability, AbilityKeyword keyword) =>
        keyword != AbilityKeyword.None && ability.CategoryKeywordAbility == (uint) keyword;

    public bool HasKeywordAction(Ability ability, EffectKeyword keywordAction) =>
        keywordAction != EffectKeyword.None && (ability.CategoryKeywordEffect & (uint) keywordAction) == (uint) keywordAction;

    public IEnumerable<RegisteredAbility> GetAbilitiesForHandlerWithTiming(AbilityHandler handler, Timing timing) =>
        GetAbilitiesRegisteredToHandler(handler).Where(ability => HasTiming(ability, timing));

    public bool HasTiming(Ability ability, Timing timing) =>
        timing != Timing.None && ability.CategoryTiming == (uint) timing;

    public Ability GetAbilityById(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)
               ?? abilityRepository.GetAbilityById(abilityId)
               ?? throw new InvalidGameStateException($"Could not find an ability for {abilityId}");
    }
    
    public RegisteredAbility GetRegisteredAbilityById(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)
               ?? throw new InvalidGameStateException($"Could not find a registered ability for {abilityId}");
    }

    public Reason GetEventReasonForAbility(RegisteredAbility? reasonAbility)
    {
        // If there is no ability specified, default to Rule to preserve existing behaviour.
        // Some callers may return a default/empty AbilityId (struct default) which has an underlying Guid.Empty.
        // Treat such values as "no ability" as well.
        if (reasonAbility is null)
        {
            return Reason.Rule;
        }

        var ruleEffectReason = (reasonAbility.AbilityTypeModifier & AbilityTypeModifier.Rule) > 0 ? Reason.Rule : Reason.Effect;
        return ruleEffectReason | (Reason)reasonAbility.ReasonModifier;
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

    public GameCard? GetOriginalSourceCard(RegisteredAbility ability)
    {
        return gameCardRepository.Get(ability.OriginalSource);
    }

    public Player? GetReasonPlayer(EventProperties eventProperties)
    {
        if (!eventProperties.ReasonAbility.HasValue)
        {
            return eventProperties.ReasonPlayer;
        }

        var ability = abilityRepository.GetRegisteredAbilityById(eventProperties.ReasonAbility.Value);
        if (ability is null)
        {
            // If the reason ability doesn't exist, return the reason player instead
            return eventProperties.ReasonPlayer;
        }

        return GetHandlerPlayer(ability);
    }

    public GameCard? GetSourceCard(RegisteredAbility ability)
    {
        return ability.Source
            .Match(
                gameCardRepository.Get,
                onCharacter: i => null,
                p => null);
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
                onCard: CardMatchesLocation,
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
            var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacterId);
            if ((characterLocation & Location.Field) > 0)
            {
                return (characterLocation & ability.Location & Location.Field) > 0;
            }
            else if (characterLocation.HasFlag(Location.Removed))
            {
                // Current rules state that the only card that matters for inherited and linked effects is the top card of the character.
                // The source cards for these effects do not matter, so simply check that the top card has not been moved out of the location.
                var nonCharacterLocation = characterLocation & ~(Location.Removed | Location.Field);
                if (nonCharacterLocation == 0)
                {
                    return true;
                }
                
                var cardLocation = gameFieldRepository.GetCardLocation(characterRepository.Get(gameCharacterId)!.TopCard);
                return (cardLocation & nonCharacterLocation) > 0;
            }

            return false;
        }

        bool CardMatchesLocation(GameCardId cardId)
        {
            var cardLocation = gameFieldRepository.GetCardLocation(cardId);
            if ((cardLocation & ability.Location & ~Location.Field) > 0)
            {
                return true;
            }

            // A card can satisfy Playing through its provisional character while retaining its revealed source-zone location.
            if (!ability.Location.HasFlag(Location.Playing) || !cardLocation.HasFlag(Location.Revealed))
            {
                return false;
            }

            // Searched by top card, as a card played from under a character still belongs to that character until it enters the field.
            return characterRepository.GetAll().Any(character =>
                character.TopCard == cardId
                && gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing));
        }
    }

    public bool IsMandatory(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        var isMandatoryByDefault = !ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Optional);
        if (isMandatoryByDefault)
        {
            return true;
        }

        if (ability.MandatoryWhen is null)
        {
            // If there is no override function, then it is always optional.
            return false;
        }
        
        // Execute the overriding function, if it returns true then it overrides 
        return ability.MandatoryWhen(
            ability.AbilityIdentifier,
            GetHandlerPlayer(ability),
            eventProperties?.TargetCards ?? [],
            eventProperties?.TargetCharacters ?? [],
            eventProperties?.TargetPlayer,
            eventProperties?.ReasonAbility,
            eventProperties?.EventReason ?? Reason.None,
            eventProperties?.ReasonPlayer);
    }
    
    public bool IsSatisfyActivationCondition(RegisteredAbility ability, EventProperties? properties)
    {
        if (ability.Activation is null)
        {
            return true;
        }

        var handlerPlayer = GetHandlerPlayer(ability);
        return ability.Activation(
            ability.AbilityIdentifier,
            handlerPlayer,
            properties?.TargetCards ?? [],
            properties?.TargetCharacters ?? [],
            properties?.TargetPlayer,
            properties?.ReasonAbility,
            properties?.EventReason ?? Reason.None,
            properties is not null ? GetReasonPlayer(properties) : null);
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
            eventProperties?.ReasonAbility,
            eventProperties?.EventReason ?? Reason.None,
            eventProperties?.ReasonPlayer);
    }
}