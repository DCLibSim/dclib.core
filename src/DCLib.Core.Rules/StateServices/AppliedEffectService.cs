namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using QueryServices.Abilities;
using QueryServices.Field;
using Repositories.GameCardRepository;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateChangeTracker;

/// <summary>
/// Provides services for managing the lifecycle and application of continuous abilities.
/// Tracks which continuous abilities are active, queries applied effects on game entities,
/// and updates the active ability state when game state changes occur.
/// </summary>
internal interface IAppliedEffectService
{
    /// <summary>
    /// Gets all currently active continuous abilities.
    /// </summary>
    /// <returns>A set of abilities that were set up as active during the last continuous check.</returns>
    public IEnumerable<RegisteredAbility> GetActiveContinuousAbilities();

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified card.
    /// </summary>
    /// <param name="card">The card to query applied effects for.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the card (ordered oldest to newest).</returns>
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCard(GameCardId card, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified character.
    /// </summary>
    /// <param name="character">The character to query applied effects for.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the character (ordered oldest to newest).</returns>
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCharacter(GameCharacterId character, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified player.
    /// </summary>
    /// <param name="player">The player to query applied effects for.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the player (ordered oldest to newest).</returns>
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified card.
    /// </summary>
    /// <param name="card">The card to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsForCard(GameCardId card, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified character.
    /// </summary>
    /// <param name="character">The character to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsForCharacter(GameCharacterId character, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type affecting the specified player.
    /// </summary>
    /// <param name="player">The player to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect);
    
    /// <summary>
    /// Gets the evaluated value from an ability's <see cref="Ability.Value"/> function. Allows caching of an already evaluated ability.
    /// </summary>
    /// <param name="ability">The ability to evaluate the value for.</param>
    /// <param name="targetCard">The card being targeted for the value evaluation.</param>
    /// <param name="targetCharacter">The character being targeted for the value evaluation.</param>
    /// <param name="targetPlayer">The player being targeted for the value evaluation.</param>
    /// <param name="targetAbility">The ability being targeted for the value evaluation.</param>
    /// <returns></returns>
    public int? GetAbilityValue(RegisteredAbility ability, GameCardId? targetCard, GameCharacterId? targetCharacter, Player? targetPlayer, AbilityId? targetAbility);
    
    /// <summary>
    /// Checks if a continuous ability is currently active as part of the card.
    /// </summary>
    /// <param name="ability">The registered continuous ability to check.</param>
    /// <param name="eventProperties">The properties of the most recent event.</param>
    /// <returns>If the registered continuous ability is active.</returns>
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null);
}

internal sealed class AppliedEffectService : IAppliedEffectService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IQueryAbilityService service;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateChangeTracker gameStateChangeTracker;
    private readonly IQueryFieldService queryFieldService;

    /// <summary>
    /// A list of registered abilities that were found to be active in the last check, used to compare which abilities are newer.
    /// </summary>
    private readonly HashSet<RegisteredAbility> previouslyActiveAbilities = [];

    /// <summary>
    /// A list of registered persistent abilities that are in <see cref="previouslyActiveAbilities"/>, and which version number they were activated in.
    /// </summary>
    private readonly Dictionary<AbilityId, int> activatedPersistentAbilities = new();
    
    // All the dictionaries for storing data regarding which continuous abilities are applying to which cards, characters, and players.
    // The abilities are ordered from oldest to newest, meaning that the newest abilities should take priority in cases where order matters.
    private readonly Dictionary<GameCardId, HashSet<AbilityId>> appliedEffectsToCards = new();
    private readonly Dictionary<GameCharacterId, HashSet<AbilityId>> appliedEffectsToCharacters = new();
    private readonly Dictionary<Player, HashSet<AbilityId>> appliedEffectsToPlayers = new();
    
    // All the dictionaries for storing data regarding the copied/granted abilities, so we can reset or delete or de-active abilities as needed.
    private record struct GrantedAbilityKey(GameCharacterId CharacterRegisteredTo, AbilityId CopyingAbility, AbilityId SourceAbility);
    private readonly Dictionary<GrantedAbilityKey, AbilityId> grantedAbilities = new();
    private readonly Dictionary<GrantedAbilityKey, List<CardFieldId>> attachedFieldIds = new();

    // The version cache so we can track the version number of the game state, in case we have an issue.
    private int gameStateVersionCache = 0;
    
    // A value cache used, so we can avoid re-evaluating the Value Function of an ability during the same game state version.
    private readonly record struct ValueCacheKey(
        AbilityId Self,
        GameCardId? TargetCard,
        GameCharacterId? TargetCharacter,
        Player? TargetPlayer,
        AbilityId? TargetAbility);
    private readonly Dictionary<ValueCacheKey, int?> abilityValueCache = new();

    public AppliedEffectService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService service,
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateChangeTracker gameStateChangeTracker,
        IQueryFieldService queryFieldService)
    {
        this.abilityRepository = abilityRepository;
        this.service = service;
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateChangeTracker = gameStateChangeTracker;
        this.queryFieldService = queryFieldService;
    }

    public IEnumerable<RegisteredAbility> GetActiveContinuousAbilities()
    {
        UpdateAppliedEffects();
        return previouslyActiveAbilities;
    }
    
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCard(GameCardId card, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectsToCards.TryGetValue(card, out var effects)
            ? effects.Select(abilityRepository.GetRegisteredAbilityById)
                .OfType<RegisteredAbility>()
                .Where(ability => ability.Effect == appliedEffect)
            : [];
    }
    
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCharacter(GameCharacterId character, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectsToCharacters.TryGetValue(character, out var effects)
            ? effects.Select(abilityRepository.GetRegisteredAbilityById)
                .OfType<RegisteredAbility>()
                .Where(ability => ability.Effect == appliedEffect)
            : [];
    }
    
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectsToPlayers.TryGetValue(player, out var effects)
            ? effects.Select(abilityRepository.GetRegisteredAbilityById)
                .OfType<RegisteredAbility>()
                .Where(ability => ability.Effect == appliedEffect)
            : [];
    }
    
    public RegisteredAbility? GetLastAppliedEffectsForCard(GameCardId card, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        var abilities = GetAppliedEffectsForCard(card, appliedEffect).ToArray();
        return abilities.Length > 0 ? GetPrioritisedAppliedEffect(card, abilities) : null;
    }
    
    public RegisteredAbility? GetLastAppliedEffectsForCharacter(GameCharacterId character, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        var abilities = GetAppliedEffectsForCharacter(character, appliedEffect).ToArray();
        return abilities.Length > 0 ? GetPrioritisedAppliedEffect(character, abilities) : null;
    }
    
    public RegisteredAbility? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        var abilities = GetAppliedEffectsForPlayer(player, appliedEffect).ToArray();
        return abilities.Length > 0 ? GetPrioritisedAppliedEffect(player, abilities) : null;
    }

    public RegisteredAbility GetPrioritisedAppliedEffect(AbilityHandler target, params RegisteredAbility[] appliedEffects)
    {
        if (appliedEffects.Length is 0)
        {
            throw new IndexOutOfRangeException($"No applied effects provided for target '{target}'");
        }

        if (appliedEffects.Length is 1)
        {
            return appliedEffects[0];
        }
        
        return appliedEffects.Max(Comparer<RegisteredAbility>.Create(CompareAbilities))!;

        // 1 = x comes later, -1 = y comes later.
        int CompareAbilities(RegisteredAbility x, RegisteredAbility y)
        {
            // Check whether one ability or the other is a persistent ability (not granted by another effect).
            var xPersistent = IsPersistent(x);
            var yPersistent = IsPersistent(y);

            // If only one of the abilities is persistent, return that ability as having a higher priority.
            if (xPersistent != yPersistent)
            {
                // If x is persistent, then it takes priority. If it is not, y takes priority.
                return xPersistent ? 1 : -1;
            }
            
            // If both are not persistent, we can skip straight to comparing which was registered later.
            if (!xPersistent)
            {
                // Check which was registered later between the two abilities were registered.
                return abilityRepository.CompareContinuousRegisteredOrder(x.AbilityIdentifier, y.AbilityIdentifier);
            }

            // If both are persistent, we want to check which one was turned active last.
            var xActivatedTime = activatedPersistentAbilities.GetValueOrDefault(x.AbilityIdentifier, -1);
            var yActivatedTime = activatedPersistentAbilities.GetValueOrDefault(y.AbilityIdentifier, -1);

            // If they are equal, do a comparison between which got activated first.
            if (xActivatedTime != yActivatedTime)
            {
                return xActivatedTime.CompareTo(yActivatedTime);
            }

            // There is currently no official ruling situation, where two persistent abilities of the same applied effect can affect the same character(s)
            // and also apply different values.
            // So for now, we simply re-use the registered order which guarantees a difference but is not reliable for non-granted abilities.
            // Check which was registered later between the two abilities were registered.
            return abilityRepository.CompareContinuousRegisteredOrder(x.AbilityIdentifier, y.AbilityIdentifier);
        }
    }

    public int? GetAbilityValue(RegisteredAbility ability, GameCardId? targetCard, GameCharacterId? targetCharacter, Player? targetPlayer, AbilityId? targetAbility)
    {
        // Implemented caching, if the caching is not efficient or causes issues we can swap to a straight run evaluation method.
        // For now the cache is implemented in case a value function calls Game Functions to retrieve other information.
        var cacheKey = new ValueCacheKey(ability.AbilityIdentifier,  targetCard, targetCharacter, targetPlayer, targetAbility);
        if (abilityValueCache.TryGetValue(cacheKey, out var value))
        {
            return value;
        }

        if (ability.Value is null)
        {
            abilityValueCache[cacheKey] = null;
            return null;
        }

        var evaluatedValue = ability.Value(ability.AbilityIdentifier, targetCard, targetCharacter, targetPlayer, targetAbility);
        abilityValueCache[cacheKey] = evaluatedValue;
        return evaluatedValue;
    }
    
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        if (ability.AbilityType is not AbilityType.Continuous)
        {
            return false;
        }

        var isHandlerLocation = service.IsHandlerInLocation(ability);
        var isSatisfyCondition = service.IsSatisfyCondition(ability, eventProperties);
        return isHandlerLocation && isSatisfyCondition;
    }

    public bool IsPersistent(RegisteredAbility ability)
    {
        // An ability is classified as a persistent ability as long as it's a Continuous Ability, and was not granted by another ability.
        // Note, these abilities will typically have a Timing attached. However, we do not plan to use the timings category for any rules mechanics.
        // If rules change, or a card can grant a persistent ability we can use the Timings Category as the check instead.
        return ability.AbilityType is AbilityType.Continuous
               && !ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted);
    }

    private void AddAppliedEffectsByAbility(RegisteredAbility ability)
    {
        // Track when this ability became active, if it is a persistent ability.
        if (IsPersistent(ability))
        {
            activatedPersistentAbilities.Add(ability.AbilityIdentifier, gameStateVersionCache);
        }
        
        // If the ability does not have a field effect or does not have a Target, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field) || ability.Target is null)
        {
            service.GetHandler(ability).Match(
                card => AddAppliedEffectToCard(ability.AbilityIdentifier, card),
                character => AddAppliedEffectToCharacter(ability.AbilityIdentifier, character),
                player => AddAppliedEffectToPlayer(ability.AbilityIdentifier, player));
            return;
        }

        var abilityHandlerPlayer = service.GetHandlerPlayer(ability);
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
        {
            // If the ability affects a player, we check that the target location is not 0 (which indicates it doesn't target said player at all).
            // If not 0, we add the effect to the appropriate player(s) based on the target location flags.
            if (ability.TargetLocation.Owner > Location.Unknown)
            {
                AddAppliedEffectToPlayer(ability.AbilityIdentifier, abilityHandlerPlayer);
            }

            if (ability.TargetLocation.Opponent > Location.Unknown)
            {
                AddAppliedEffectToPlayer(ability.AbilityIdentifier, Player.InvertPlayer(abilityHandlerPlayer));
            }
        }

        // If the ability does not affect a player, get all matching cards and characters to its targeting condition.
        // Then add the effect to all of those cards or characters.
        var matchingCards = queryFieldService.GetMatchingCards(
            referencePlayer: abilityHandlerPlayer,
            locationSelf: ability.TargetLocation.Owner,
            locationOpponent: ability.TargetLocation.Opponent,
            filter: card => ability.Target(ability.AbilityIdentifier, card.GlobalId, null, null, null));
        foreach (var card in matchingCards)
        {
            AddAppliedEffectToCard(ability.AbilityIdentifier, card.GlobalId);
        }

        var matchingCharacters = queryFieldService.GetMatchingCharacters(
            referencePlayer: abilityHandlerPlayer,
            locationSelf: ability.TargetLocation.Owner,
            locationOpponent: ability.TargetLocation.Opponent,
            filter: character => ability.Target(ability.AbilityIdentifier, null, character.CharacterIdentifier, null, null));
        foreach (var character in matchingCharacters)
        {
            AddAppliedEffectToCharacter(ability.AbilityIdentifier, character.CharacterIdentifier);
        }
    }

    private bool AddAppliedEffectToCard(AbilityId abilityId, GameCardId cardId)
    {
        if (appliedEffectsToCards.TryGetValue(cardId, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToCards[cardId] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    private bool AddAppliedEffectToCharacter(AbilityId abilityId, GameCharacterId cardId)
    {
        if (appliedEffectsToCharacters.TryGetValue(cardId, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToCharacters[cardId] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    private bool AddAppliedEffectToPlayer(AbilityId abilityId, Player player)
    {
        if (appliedEffectsToPlayers.TryGetValue(player, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToPlayers[player] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    private void AddGrantedAbilityByAbility(RegisteredAbility ability)
    {
        if (ability.Effect is AppliedEffect.DuplicateAsStackAbility)
        {
            var handler = service.GetHandler(ability).AsCharacter;
            var cardsToCopyFrom = ability.AbilityTypeModifier is AbilityTypeModifier.Field
                ? queryFieldService.GetMatchingCards(
                    referencePlayer: service.GetHandlerPlayer(ability),
                    locationSelf: ability.TargetLocation.Owner,
                    locationOpponent: ability.TargetLocation.Opponent,
                    filter: card => ability.Target(ability.AbilityIdentifier,
                        card.GlobalId,
                        null,
                        null,
                        null))
                : queryFieldService.GetCardsFromStack(
                    gameCharacterId: handler,
                    stackLocation: ability.TargetLocation.Owner,
                    filter: card => ability.Target(ability.AbilityIdentifier,
                        card.GlobalId,
                        null,
                        null,
                        null));
            
            // Get all abilities from the target cards with the 'Character' modifier and registered to those cards.
            // These abilities should be changed to have no modifier, and be registered to the character.
            // TODO: Get all abilities from the ability repository based on the conditions.
            var abilitiesToCopy = cardsToCopyFrom
                .SelectMany(card => abilityRepository.GetAbilitiesRegisteredToOriginalHandler(card.GlobalId)
                    // If the ability evaluates to null because it has no ability function, then the ability will always be copied.
                    .Where(a  => (GetAbilityValue(ability, card.GlobalId, handler, null, a.AbilityIdentifier) ?? 1) > 0)
                    .Select(a => (Card: card, Ability: a)))
                .Where(a => (a.Ability.Location & ability.Location & Location.Field) > 0)
                .Where(a => a.Ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Character))
                .ToList();
            var copiedAbilityIds = abilitiesToCopy
                .Select(a => a.Ability.AbilityIdentifier)
                .ToHashSet();

            // Remove existing copied abilities
            var existingCopies = grantedAbilities.Keys
                .Where(key => key.CharacterRegisteredTo == handler && key.CopyingAbility == ability.AbilityIdentifier)
                .ToList();
            foreach (var existingCopy in existingCopies.Where(key => !copiedAbilityIds.Contains(key.SourceAbility)))
            {
                var fieldIds = attachedFieldIds.GetValueOrDefault(existingCopy, [ ]);
                if (fieldIds.Count > 0 && gameCardRepository.CheckActiveFieldIds(fieldIds).Count() != fieldIds.Count)
                {
                    // If one of the card(s) have moved zone(s), remove the ability completely.
                    CompletelyRemoveCopiedAbility(existingCopy);
                }
                else
                {
                    abilityRepository.UnregisterAbility(grantedAbilities[existingCopy]);
                }
            }
            
            foreach (var (card, abilityToCopy) in abilitiesToCopy)
            {
                var prevTypeModifier = abilityToCopy.AbilityTypeModifier;
                
                // For copied abilities, if the source ability is from a card (direct source, not queried from ability service handler).
                List<CardFieldId> copiedAbilityFieldIds = [card.FieldId];
                CardFieldId? copiedCardFieldId;
                if (ability.Handler.IsCard && (copiedCardFieldId = gameCardRepository.Get(ability.Handler.AsCard)?.FieldId) is not null)
                {
                    copiedAbilityFieldIds.Add(copiedCardFieldId.Value);
                }

                var key = new GrantedAbilityKey(handler,
                    ability.AbilityIdentifier,
                    abilityToCopy.AbilityIdentifier);
                if (attachedFieldIds.TryGetValue(key,
                        out var existingFieldIds)
                    && !existingFieldIds.SequenceEqual(copiedAbilityFieldIds))
                {
                    CompletelyRemoveCopiedAbility(key);
                }

                // Remove the Character type modifier, but keep all other modifiers.
                var newCharacterTypeModifier = (gameFieldRepository.GetCardLocation(card.GlobalId) & Location.Character) switch
                {
                    Location.TopCard => AbilityTypeModifier.Character,
                    Location.DigivolutionCard => AbilityTypeModifier.Inherited,
                    Location.LinkedCard => AbilityTypeModifier.Link,
                    _ => throw new ArgumentOutOfRangeException(nameof(card),
                        $"Card '{card.GlobalId}' is not in a valid location to copy its ability '{abilityToCopy.AbilityIdentifier}' to character '{handler}'.")
                };
                var newTypeModifier = (prevTypeModifier & ~AbilityTypeModifier.Character) | newCharacterTypeModifier;
                RegisterOrReactivateAbility(handler,
                    abilityToCopy.AbilityIdentifier,
                    newTypeModifier,
                    card.GlobalId,
                    copiedAbilityFieldIds);
            }
        }
        else
        {
            var characters = queryFieldService.GetMatchingCharacters(
                referencePlayer: service.GetHandlerPlayer(ability),
                locationSelf: ability.TargetLocation.Owner,
                locationOpponent: ability.TargetLocation.Opponent,
                filter: character => ability.Target(ability.AbilityIdentifier,
                    null,
                    character.CharacterIdentifier,
                    null,
                    null));
            
            // TODO: Replace this placeholder, by using the Ability's Label Object instead.
            var abilityToCopy = new AbilityId();
            foreach (var character in characters)
            {
                RegisterOrReactivateAbility(character.CharacterIdentifier, abilityToCopy);
            }
        }

        bool RegisterOrReactivateAbility(
            GameCharacterId character,
            AbilityId copiedAbility,
            AbilityTypeModifier? newTypeModifier = null,
            AbilityHandler? handler = null,
            List<CardFieldId>? copiedAbilityFieldIds = null)
        {
            var key = new GrantedAbilityKey(character,
                ability.AbilityIdentifier,
                copiedAbility);
            if (grantedAbilities.TryGetValue(key, out var grantedAbility))
            {
                if (abilityRepository.GetRegisteredAbilityById(grantedAbility) is { } registeredGrantedAbility)
                {
                    // Reactivate the ability if there exists an ability already.
                    return ReactivateRegisteredAbility(character, registeredGrantedAbility, newTypeModifier, handler);
                }
                
                abilityRepository.RegisterAbility(grantedAbility, handler ?? character);
                return true;
            }

            var newAbility = abilityRepository.CloneAbility(copiedAbility);
            if (newTypeModifier is not null)
            {
                abilityRepository.SetAbilityTypeModifier(newAbility,
                    newTypeModifier.Value);
            }
            
            grantedAbilities[key] = newAbility;
            abilityRepository.RegisterAbility(newAbility, handler ?? character);

            if (copiedAbilityFieldIds is not null)
            {
                attachedFieldIds[key] = copiedAbilityFieldIds;
            }
            
            return true;
        }
        
        bool ReactivateRegisteredAbility(GameCharacterId character, RegisteredAbility grantedAbility, AbilityTypeModifier? newTypeModifier = null, AbilityHandler? handler = null)
        {
            if (ability.Effect is not AppliedEffect.DuplicateAsStackAbility || newTypeModifier is null || newTypeModifier == grantedAbility.AbilityTypeModifier)
            {
                // If nothing will change, return to prevent marking a change.
                return false;
            }

            if (!abilityRepository.UnregisterAbility(grantedAbility.AbilityIdentifier))
            {
                throw new InvalidOperationException($"Could not unregister duplicated ability '{grantedAbility}' before updating its type modifier.");
            }

            abilityRepository.SetAbilityTypeModifier(grantedAbility.AbilityIdentifier, newTypeModifier.Value);
            abilityRepository.RegisterAbility(grantedAbility.AbilityIdentifier, handler ?? character);
            return true;

        }
    }

    private void CompletelyRemoveCopiedAbility(GrantedAbilityKey key)
    {
        var grantedAbilityId = grantedAbilities[key];
        var existingCopyAbility = abilityRepository.GetRegisteredAbilityById(grantedAbilityId);
        var (handlerGroup, _, _, _) = existingCopyAbility is not null
            ? service.GetAbilityActivationCountInformation(existingCopyAbility)
            : (null, null, 1, ResetEvent.None);
        if (existingCopyAbility is not null && handlerGroup is not null)
        {
            abilityRepository.ResetActivationCountForHandlerGroup(handlerGroup);
        }
                    
        abilityRepository.RemoveAbility(grantedAbilityId);
        grantedAbilities.Remove(key);
        attachedFieldIds.Remove(key);
        activatedPersistentAbilities.Remove(grantedAbilityId);
    }

    private List<RegisteredAbility> GetActiveRegisteredAbilities(EventProperties? eventProperties = null)
    {
        return abilityRepository.GetContinuousAbilities()
            .Where(ability => IsActive(ability, eventProperties))
            .ToList();
    }

    private void RemoveAppliedEffectsByAbility(RegisteredAbility ability)
    {
        // If the ability is a persistent ability, we should remove it from the version tracking.
        if (IsPersistent(ability))
        {
            activatedPersistentAbilities.Remove(ability.AbilityIdentifier);
        }
        
        // If the ability does not have a field effect, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            var result = service.GetHandler(ability).Match(
                card => RemoveAppliedEffectFromCard(ability.AbilityIdentifier, card),
                character => RemoveAppliedEffectFromCharacter(ability.AbilityIdentifier, character),
                player => RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, player));

            if (!result && (ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard) > 0)
            {
                // As the character and the card relationship may have been cleared, we should just completely clear it out.
                foreach (var characters in appliedEffectsToCharacters)
                {
                    if (characters.Value.Remove(ability.AbilityIdentifier) && characters.Value.Count is 0)
                    {
                        appliedEffectsToCharacters.Remove(characters.Key);
                    }
                }
            }
            
            return;
        }

        var abilityHandlerPlayer = service.GetHandlerPlayer(ability);
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
        {
            // If the ability affects a player, we check that the target location is not 0 (which indicates it doesn't target said player at all).
            // If not 0, we add the effect to the appropriate player(s) based on the target location flags.
            if (ability.TargetLocation.Owner > Location.Unknown)
            {
                RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, abilityHandlerPlayer);
            }

            if (ability.TargetLocation.Opponent > Location.Unknown)
            {
                RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, Player.InvertPlayer(abilityHandlerPlayer));
            }
        }

        // If the ability does not affect a player, find all instances where the ability was applied to a card or character, and remove the ability.
        foreach (var cards in appliedEffectsToCards)
        {
            if (cards.Value.Remove(ability.AbilityIdentifier) && cards.Value.Count is 0)
            {
                appliedEffectsToCards.Remove(cards.Key);
            }
        }
        
        foreach (var characters in appliedEffectsToCharacters)
        {
            if (characters.Value.Remove(ability.AbilityIdentifier) && characters.Value.Count is 0)
            {
                appliedEffectsToCharacters.Remove(characters.Key);
            }
        }
    }

    private bool RemoveAppliedEffectFromCard(AbilityId abilityId, GameCardId cardId)
    {
        if (!appliedEffectsToCards.TryGetValue(cardId, out var appliedEffects))
        {
            return false;
        }

        return appliedEffects.Remove(abilityId);
    }

    private bool RemoveAppliedEffectFromCharacter(AbilityId abilityId, GameCharacterId characterId)
    {
        if (!appliedEffectsToCharacters.TryGetValue(characterId, out var appliedEffects))
        {
            return false;
        }

        return appliedEffects.Remove(abilityId);
    }

    private bool RemoveAppliedEffectFromPlayer(AbilityId abilityId, Player player)
    {
        if (!appliedEffectsToPlayers.TryGetValue(player, out var appliedEffects))
        {
            return false;
        }

        return appliedEffects.Remove(abilityId);
    }

    private void RemoveAbilitiesGrantedBy(RegisteredAbility ability)
    {
        var keysForAbility = grantedAbilities.Keys
            .Where(key => key.CopyingAbility == ability.AbilityIdentifier)
            .ToList();
        
        // If the character it is assigned to is no longer existing, we can delete (reset) it as it can never be re-activated.
        // If the character exists, but the copying ability is not active, de-activate the copied abilities without resetting them.
        var resolvedHandler = service.GetHandler(ability);
        var reset = !resolvedHandler.IsCharacter
            || gameCharacterRepository.Get(resolvedHandler.AsCharacter) is null;
        foreach (var key in keysForAbility)
        {
            // If the ability is a copied ability that is copied from a card that has had its field identifier reset, we should delete it as it can never be re-activated.
            // If the ability is a copied ability that had its copying card's field identifier reset, we should delete it as it can never be re-activated.
            var fieldIds = attachedFieldIds.GetValueOrDefault(key, []);
            if (reset || (fieldIds.Count > 0 && gameCardRepository.CheckActiveFieldIds(fieldIds).Count() != fieldIds.Count))
            {
                CompletelyRemoveCopiedAbility(key);
            }
            else
            {
                abilityRepository.UnregisterAbility(grantedAbilities[key]);
            }
        }
    }

    private void UpdateAppliedEffects(EventProperties? eventProperties = null)
    {
        int changes;
        do
        {
            abilityValueCache.Clear();
            changes = UpdateAppliedEffectsSingle(eventProperties);
            if (changes > 0)
            {
                // If new continuous abilities have been activated, this can change the game state and change the conditions for other applied effects.
                // So re-run the applied effect service.
                gameStateChangeTracker.MarkChanged();
            }
        } while (changes > 0);
    }

    private int UpdateAppliedEffectsSingle(EventProperties? eventProperties = null)
    {
        if (gameStateVersionCache >= gameStateChangeTracker.Version)
        {
            // As the game state has not updated, we do not need to update the applied effects.
            return 0;
        }
        
        gameStateVersionCache = gameStateChangeTracker.Version;

        var changes = 0;
        var activeContinuousAbilities = GetActiveRegisteredAbilities(eventProperties)
            .OrderByDescending(a => a.Effect is AppliedEffect.GrantAbilities or AppliedEffect.DuplicateAsStackAbility)
            .ToHashSet();
        
        // Remove applied effects that no longer apply.
        var removedAbilities = previouslyActiveAbilities.Where(aId => activeContinuousAbilities.All(a => a != aId));
        foreach (var ability in removedAbilities)
        {
            previouslyActiveAbilities.Remove(ability);
            if (ability.Effect is AppliedEffect.GrantAbilities or AppliedEffect.DuplicateAsStackAbility)
            {
                RemoveAbilitiesGrantedBy(ability);
            }
            else
            {
                RemoveAppliedEffectsByAbility(ability);
            }
            
            changes++;
        }
        
        // Get the applied effects that remained active, that we need to update. Only Field-type applied effects need to be updated, as non-Fields have no targets to
        // update against and only target the handler itself.
        var remainingActiveAbilities = activeContinuousAbilities.Where(previouslyActiveAbilities.Contains);
        foreach (var ability in remainingActiveAbilities)
        {
            if (ability.Effect is AppliedEffect.GrantAbilities or AppliedEffect.DuplicateAsStackAbility)
            {
                AddGrantedAbilityByAbility(ability);
            }
            else
            {
                RemoveAppliedEffectsByAbility(ability);
                AddAppliedEffectsByAbility(ability);
            }
        }
        
        
        // Handle applying all new applied effects from the list of new abilities that weren't meeting their condition before.
        foreach (var ability in activeContinuousAbilities.Except(remainingActiveAbilities))
        {
            previouslyActiveAbilities.Add(ability);
            if (ability.Effect is AppliedEffect.GrantAbilities or AppliedEffect.DuplicateAsStackAbility)
            {
                AddGrantedAbilityByAbility(ability);
            }
            else
            {
                AddAppliedEffectsByAbility(ability);
            }

            changes++;
        }

        return changes;
    }
}