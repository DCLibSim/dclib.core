namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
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
    public RegisteredAbility? GetLastAppliedEffectsForCard(GameCard card, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified character.
    /// </summary>
    /// <param name="character">The character to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsForCharacter(GameCharacter character, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type affecting the specified player.
    /// </summary>
    /// <param name="player">The player to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public RegisteredAbility? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect);
    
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
    private readonly QueryFieldService queryFieldService;
    private readonly ResetService resetService;

    /// <summary>
    /// A list of registered abilities that were found to be active in the last check, used to compare which abilities are newer.
    /// </summary>
    private readonly HashSet<RegisteredAbility> previouslyActiveAbilities = [];
    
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

    public AppliedEffectService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService service,
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateChangeTracker gameStateChangeTracker,
        QueryFieldService queryFieldService,
        ResetService resetService)
    {
        this.abilityRepository = abilityRepository;
        this.service = service;
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateChangeTracker = gameStateChangeTracker;
        this.queryFieldService = queryFieldService;
        this.resetService = resetService;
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
    
    public RegisteredAbility? GetLastAppliedEffectsForCard(GameCard card, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectsToCards.TryGetValue(card.GlobalId, out var effects)
            ? effects.Select(abilityRepository.GetRegisteredAbilityById)
                .OfType<RegisteredAbility>()
                .LastOrDefault(ability => ability.Effect == appliedEffect)
            : null;
    }
    
    public RegisteredAbility? GetLastAppliedEffectsForCharacter(GameCharacter character, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectsToCharacters.TryGetValue(character.CharacterIdentifier, out var effects)
            ? effects.Select(abilityRepository.GetRegisteredAbilityById)
                .OfType<RegisteredAbility>()
                .LastOrDefault(ability => ability.Effect == appliedEffect)
            : null;
    }
    
    public RegisteredAbility? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectsToPlayers.TryGetValue(player, out var effects)
            ? effects.Select(abilityRepository.GetRegisteredAbilityById)
                .OfType<RegisteredAbility>()
                .LastOrDefault(ability => ability.Effect == appliedEffect)
            : null;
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

    private void AddAppliedEffectsByAbility(RegisteredAbility ability)
    {
        // If the ability does not have a field effect, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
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
            // If the ability affects a player, we check that the target location is not 0 (which would indicate it doesn't target said player at all),
            // and if so we add the effect to the appropriate player(s) based on the target location flags.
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
                    .Where(a  => ability.Value is null || ability.Value(
                        ability.AbilityIdentifier,
                        card.GlobalId,
                        handler,
                        null,
                        a.AbilityIdentifier) > 0)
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
                CardFieldId? copiedCardFieldId = null;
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
                var newTypeModifier = (prevTypeModifier & ~AbilityTypeModifier.Character) | (AbilityTypeModifier) newCharacterTypeModifier;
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
                RegisterOrReactivateAbility(character.CharacterIdentifier,
                    abilityToCopy,
                    null);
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
        var existingCopyAbility = abilityRepository.GetRegisteredAbilityById(grantedAbilities[key]);
        var (handlerGroup, _, _, _) = existingCopyAbility is not null
            ? service.GetAbilityActivationCountInformation(existingCopyAbility)
            : (null, null, 1, ResetEvent.None);
        if (existingCopyAbility is not null && handlerGroup is not null)
        {
            abilityRepository.ResetActivationCountForHandlerGroup(handlerGroup);
        }
                    
        abilityRepository.RemoveAbility(grantedAbilities[key]);
        grantedAbilities.Remove(key);
        attachedFieldIds.Remove(key);
    }

    private List<RegisteredAbility> GetActiveRegisteredAbilities(EventProperties? eventProperties = null)
    {
        return abilityRepository.GetContinuousAbilities()
            .Where(ability => IsActive(ability, eventProperties))
            .ToList();
    }

    private void RemoveAppliedEffectsByAbility(RegisteredAbility ability)
    {
        // If the ability does not have a field effect, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            service.GetHandler(ability).Match(
                card => RemoveAppliedEffectFromCard(ability.AbilityIdentifier, card),
                character => RemoveAppliedEffectFromCharacter(ability.AbilityIdentifier, character),
                player => RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, player));
            return;
        }

        var abilityHandlerPlayer = service.GetHandlerPlayer(ability);
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
        {
            // If the ability affects a player, we check that the target location is not 0 (which would indicate it doesn't target said player at all),
            // and if so we add the effect to the appropriate player(s) based on the target location flags.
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