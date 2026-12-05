namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect;

using Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateChangeTracker;
using Models;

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

    private readonly AppliedEffectTracker appliedEffectTracker = new();
    private readonly GrantedAbilityTracker grantedAbilityTracker = new();

    // The version cache so we can track the version number of the game state, in case we have an issue.
    private int gameStateVersionCache = 0;
    
    // A value cache used, so we can avoid re-evaluating the Value Function of an ability during the same game state version.
    private readonly record struct ValueCacheKey(
        AbilityId Self,
        GameCardId? TargetCard,
        GameCharacterId? TargetCharacter,
        Player? TargetPlayer,
        AbilityId? TargetAbility,
        Reason TargetReason);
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
    
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCard(GameCardId card, params AppliedEffect[] appliedEffects)
    {
        UpdateAppliedEffects();
        return appliedEffectTracker.GetAppliedEffectsForCard(card)
            .Select(abilityRepository.GetRegisteredAbilityById)
            .OfType<RegisteredAbility>()
            .Where(ability => appliedEffects.Contains(ability.Effect))
            .Where(a => IsApplicableDespiteImmunity(a, card));
    }
    
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCharacter(GameCharacterId character, params AppliedEffect[] appliedEffects)
    {
        UpdateAppliedEffects();
        return appliedEffectTracker.GetAppliedEffectsForCharacter(character)
            .Select(abilityRepository.GetRegisteredAbilityById)
            .OfType<RegisteredAbility>()
            .Where(ability => appliedEffects.Contains(ability.Effect))
            .Where(a => IsApplicableDespiteImmunity(a, character));
    }

    public IEnumerable<RegisteredAbility> GetAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        UpdateAppliedEffects();
        return appliedEffectTracker.GetAppliedEffectsForPlayer(player)
            .Select(abilityRepository.GetRegisteredAbilityById)
            .OfType<RegisteredAbility>()
            .Where(ability => ability.Effect == appliedEffect);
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
            var persistentCompareResult = appliedEffectTracker.ComparePersistencePriority(x.AbilityIdentifier, y.AbilityIdentifier);
            if (persistentCompareResult != 0)
            {
                // If the result is not 0, they have a different priority and can be returned.
                return persistentCompareResult;
            }

            // There is currently no official ruling situation, where two persistent abilities of the same applied effect can affect the same character(s)
            // and also apply different values.
            // So for now, we simply re-use the registered order which guarantees a difference but is not reliable for non-granted abilities.
            // Check which was registered later between the two abilities were registered.
            return abilityRepository.CompareContinuousRegisteredOrder(x.AbilityIdentifier, y.AbilityIdentifier);
        }
    }

    public int? GetAbilityValue(
        RegisteredAbility ability,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason)
    {
        // Implemented caching, if the caching is not efficient or causes issues we can swap to a straight run evaluation method.
        // For now the cache is implemented in case a value function calls Game Functions to retrieve other information.
        var cacheKey = new ValueCacheKey(ability.AbilityIdentifier,  targetCard, targetCharacter, targetPlayer, targetAbility, targetReason);
        if (abilityValueCache.TryGetValue(cacheKey, out var value))
        {
            return value;
        }

        if (ability.Value is null)
        {
            abilityValueCache[cacheKey] = null;
            return null;
        }

        var evaluatedValue = ability.Value(ability.AbilityIdentifier, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason);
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
        return ability.AbilityType is AbilityType.Continuous && !ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted);
    }

    private void AddAppliedEffectsByAbility(RegisteredAbility ability)
    {
        if (IsPersistent(ability))
        {
            // If it is a persistent ability, we need to track at what point in the game state it became active.
            appliedEffectTracker.AddAbilityAsPersistent(ability.AbilityIdentifier, gameStateVersionCache);
        }
        
        // If the ability does not have a field effect or does not have a Target, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            service.GetHandler(ability).Match(
                card => appliedEffectTracker.AddAppliedEffectToCard(ability.AbilityIdentifier, card),
                character => appliedEffectTracker.AddAppliedEffectToCharacter(ability.AbilityIdentifier, character),
                player => appliedEffectTracker.AddAppliedEffectToPlayer(ability.AbilityIdentifier, player));
            return;
        }

        var abilityHandlerPlayer = service.GetHandlerPlayer(ability);
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
        {
            // If the ability affects a player, we check that the target location is not 0 (which indicates it doesn't target said player at all).
            // If not 0, we add the effect to the appropriate player(s) based on the target location flags.
            if (ability.TargetLocation.Owner > Location.Unknown)
            {
                appliedEffectTracker.AddAppliedEffectToPlayer(ability.AbilityIdentifier, abilityHandlerPlayer);
            }

            if (ability.TargetLocation.Opponent > Location.Unknown)
            {
                appliedEffectTracker.AddAppliedEffectToPlayer(ability.AbilityIdentifier, Player.InvertPlayer(abilityHandlerPlayer));
            }
        }

        // If the ability does not affect a player, get all matching cards and characters to its targeting condition.
        // Then add the effect to all of those cards or characters.
        var matchingCards = queryFieldService.GetMatchingCardsForAppliedEffects(
            referencePlayer: abilityHandlerPlayer,
            locationSelf: ability.TargetLocation.Owner,
            locationOpponent: ability.TargetLocation.Opponent,
            filter: card => EvaluateTarget(ability, card.GlobalId, null, null, null));
        foreach (var card in matchingCards)
        {
            appliedEffectTracker.AddAppliedEffectToCard(ability.AbilityIdentifier, card.GlobalId);
        }

        var matchingCharacters = queryFieldService.GetMatchingCharacters(
            referencePlayer: abilityHandlerPlayer,
            locationSelf: ability.TargetLocation.Owner,
            locationOpponent: ability.TargetLocation.Opponent,
            filter: character => EvaluateTarget(ability, null, character.CharacterIdentifier, null, null));
        foreach (var character in matchingCharacters)
        {
            appliedEffectTracker.AddAppliedEffectToCharacter(ability.AbilityIdentifier, character.CharacterIdentifier);
        }
    }

    private void AddGrantedAbilityByAbility(RegisteredAbility ability)
    {
        if (ability.Effect is AppliedEffect.DuplicateAsStackAbility)
        {
            var handler = service.GetHandler(ability).AsCharacter;
            var cardsToCopyFrom = ability.AbilityTypeModifier is AbilityTypeModifier.Field
                ? queryFieldService.GetMatchingCardsForAppliedEffects(
                    referencePlayer: service.GetHandlerPlayer(ability),
                    locationSelf: ability.TargetLocation.Owner,
                    locationOpponent: ability.TargetLocation.Opponent,
                    filter: card => EvaluateTarget(ability, card.GlobalId, null, null, null))
                : queryFieldService.GetCardsFromStack(
                    gameCharacterId: handler,
                    stackLocation: ability.TargetLocation.Owner,
                    filter: card => EvaluateTarget(ability, card.GlobalId, null, null, null));
            
            // Get all abilities from the target cards with the 'Character' modifier and registered to those cards.
            // These abilities should be changed to have no modifier, and be registered to the character.
            var abilitiesToCopy = cardsToCopyFrom
                .SelectMany(card => abilityRepository.GetAbilitiesRegisteredToOriginalHandler(card.GlobalId)
                    // If the ability evaluates to null because it has no ability function, then the ability will always be copied.
                    .Where(a  => (GetAbilityValue(ability, card.GlobalId, handler, null, a.AbilityIdentifier, Reason.None) ?? 1) > 0)
                    .Select(a => (Card: card, Ability: a)))
                .Where(a => (a.Ability.Location & ability.Location & Location.Field) > 0)
                .Where(a => a.Ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Character))
                .ToList();
            var copiedAbilityIds = abilitiesToCopy
                .Select(a => a.Ability.AbilityIdentifier)
                .ToHashSet();

            // Remove existing copied abilities
            var existingCopies = grantedAbilityTracker.GetAllGrantedAbilityKeys()
                .Where(key => key.CharacterRegisteredTo == handler && key.CopyingAbility == ability.AbilityIdentifier)
                .ToList();
            foreach (var existingCopy in existingCopies.Where(key => !copiedAbilityIds.Contains(key.SourceAbility)))
            {
                var fieldIds = grantedAbilityTracker.GetFieldIdsForAbilityKey(existingCopy);
                if (fieldIds.Count > 0 && gameCardRepository.CheckActiveFieldIds(fieldIds).Count() != fieldIds.Count)
                {
                    // If one of the card(s) have moved zone(s), remove the ability completely.
                    CompletelyRemoveCopiedAbility(existingCopy);
                }
                else
                {
                    UnregisterGrantedAbility(existingCopy);
                }
            }
            
            foreach (var (cardToCopyFrom, abilityToCopy) in abilitiesToCopy)
            {
                var prevTypeModifier = abilityToCopy.AbilityTypeModifier;
                
                // For copied abilities, if the source ability is from a card (direct source, not queried from ability service handler).
                List<CardFieldId> copiedAbilityFieldIds = [cardToCopyFrom.FieldId];
                CardFieldId? copiedCardFieldId;
                if (ability.Handler.IsCard && (copiedCardFieldId = gameCardRepository.Get(ability.Handler.AsCard)?.FieldId) is not null)
                {
                    copiedAbilityFieldIds.Add(copiedCardFieldId.Value);
                }

                var key = new GrantedAbilityKey(handler, ability.AbilityIdentifier, abilityToCopy.AbilityIdentifier);
                var fieldIds = grantedAbilityTracker.GetFieldIdsForAbilityKey(key);
                if (fieldIds.Count > 0 && !fieldIds.SequenceEqual(copiedAbilityFieldIds))
                {
                    // If the field identifiers don't match to what our expected field identifiers are.
                    // We need to completely remove the copied ability as all new reactivations are considered completely new abilities with new identifiers.
                    CompletelyRemoveCopiedAbility(key);
                }
                
                // As we are registering the abilities, as a duplicate copy to the card we're copying from rather than to the character itself.
                // This is done so that the activation count limit is tied to the card we are copying from.
                var newCharacterTypeModifier = (gameFieldRepository.GetCardLocation(cardToCopyFrom.GlobalId) & Location.Character) switch
                {
                    Location.TopCard => AbilityTypeModifier.Character,
                    Location.DigivolutionCard => AbilityTypeModifier.Inherited,
                    Location.LinkedCard => AbilityTypeModifier.Link,
                    _ => throw new ArgumentOutOfRangeException(nameof(cardToCopyFrom),
                        $"Card '{cardToCopyFrom.GlobalId}' is not in a valid location to copy its ability '{abilityToCopy.AbilityIdentifier}' to character '{handler}'.")
                };
                var newTypeModifier = (prevTypeModifier & ~AbilityTypeModifier.Character) | newCharacterTypeModifier | AbilityTypeModifier.Granted;
                RegisterOrReactivateAbility(handler, abilityToCopy.AbilityIdentifier, ability, newTypeModifier, cardToCopyFrom.GlobalId, copiedAbilityFieldIds);
            }
        }
        else
        {
            var characters = queryFieldService.GetMatchingCharacters(
                referencePlayer: service.GetHandlerPlayer(ability),
                locationSelf: ability.TargetLocation.Owner,
                locationOpponent: ability.TargetLocation.Opponent,
                filter: character => EvaluateTarget(ability, null, character.CharacterIdentifier, null, null));

            var abilityToCopy = new AbilityId(ability.LabelObject);
            if (abilityRepository.GetAbilityById(abilityToCopy) == null)
            {
                throw new InvalidGameStateException($"Ability '{abilityToCopy}' was not found.");
            }
            
            foreach (var character in characters)
            {
                var prevTypeModifier = abilityRepository.GetAbilityTypeModifier(abilityToCopy);
                var newTypeModifier = prevTypeModifier | AbilityTypeModifier.Granted;
                RegisterOrReactivateAbility(character.CharacterIdentifier, abilityToCopy, ability, newTypeModifier);
            }
        }

        bool RegisterOrReactivateAbility(GameCharacterId character,
            AbilityId copiedAbility,
            RegisteredAbility copier,
            AbilityTypeModifier? newModifier = null,
            AbilityHandler? handler = null,
            List<CardFieldId>? associatedFieldIds = null)
        {
            if (gameFieldRepository.GetCharacterLocation(character).HasFlag(Location.Removed))
            {
                // If the character is removed, we want to freeze all applied effects on it, keeping its state as it was when it was removed.
                return false;
            }

            var key = new GrantedAbilityKey(character, copier.AbilityIdentifier, copiedAbility);

            // The ability is still granted when the character is immune to the effect granting it, but it is not registered (active).
            // This keeps the same ability instance for the key, whether or not the immunity applies. The immunity is checked against the character
            // receiving the ability, even when the ability is registered to a card instead (duplicated abilities).
            var isImmune = !IsApplicableDespiteImmunity(copier, character);
            if (grantedAbilityTracker.TryGetGrantedAbilityByKey(key, out var grantedAbility))
            {
                // If an ability was granted already, we want to reactivate or register the ability.
                if (abilityRepository.GetRegisteredAbilityById(grantedAbility) is { } registeredAbility)
                {
                    if (isImmune)
                    {
                        // Unregister the ability while the character is immune, so it can be registered again as the same ability once it stops.
                        return UnregisterGrantedAbility(registeredAbility);
                    }

                    // As the granted ability is already registered, we simply want to make sure it's registered correctly.
                    if (copier.Effect is not AppliedEffect.DuplicateAsStackAbility || newModifier is null || newModifier == registeredAbility.AbilityTypeModifier)
                    {
                        // If an effect is granting the ability and not duplicating, then we don't need to do anything because the type modifier will not change.
                        // If nothing will change, return to prevent marking a change.
                        return false;
                    }

                    // Unregister the ability so that we can update the type modifier with the new value before re-registering.
                    if (!UnregisterGrantedAbility(registeredAbility))
                    {
                        throw new InvalidGameOperationException($"Could not unregister duplicated ability '{grantedAbility}' before updating its type modifier.");
                    }

                    abilityRepository.SetAbilityTypeModifier(registeredAbility.AbilityIdentifier, newModifier.Value);
                    abilityRepository.RegisterAbility(registeredAbility.AbilityIdentifier, handler ?? character);
                    return true;
                }

                if (isImmune)
                {
                    // The ability stays unregistered while the character is immune.
                    return false;
                }

                // Register the ability once again.
                abilityRepository.RegisterAbility(grantedAbility, handler ?? character);
                return true;
            }

            // Clone the ability, the source card should be from the copier rather than the original's source.
            // This is because this is an effect that is actively applying to another handler.
            var newAbility = abilityRepository.CloneAbility(copiedAbility, service.GetHandler(copier));
            if (newModifier is not null)
            {
                abilityRepository.SetAbilityTypeModifier(newAbility, newModifier.Value);
            }

            var oldAbility = grantedAbilityTracker.AddGrantedAbility(key, newAbility, associatedFieldIds);
            if (oldAbility.HasValue)
            {
                // If a value was returned, this is because there was an old value that needs to be cleared.
                abilityRepository.RemoveAbility(oldAbility.Value);
            }

            if (isImmune)
            {
                // The ability is granted, but is not registered until the character stops being immune.
                return false;
            }

            abilityRepository.RegisterAbility(newAbility, handler ?? character);
            return true;
        }
    }

    private bool CharacterIsRemovedState(GameCharacterId character)
    {
        return gameFieldRepository.GetCharacterLocation(character).HasFlag(Location.Removed);
    }

    private void CompletelyRemoveCopiedAbility(GrantedAbilityKey key)
    {
        // Completely remove the ability, and not just unregister the ability, as the ability will never be re-activated if the copying ability is no longer active.
        var grantedAbilityId = grantedAbilityTracker.GetGrantedAbilityByKey(key);
        var existingCopyAbility = abilityRepository.GetRegisteredAbilityById(grantedAbilityId);

        AbilityHandler? handler = existingCopyAbility is not null
            ? service.GetHandler(existingCopyAbility)
            : null;
        if (handler is not null && handler.Value.IsCharacter && gameFieldRepository.GetCharacterLocation(handler.Value.AsCharacter).HasFlag(Location.Removed))
        {
            // If the character is removed, we want to freeze all applied effects on it, keeping its state as it was when it was removed.
            // This is the ruling used for [On Deletion] effects, which activate after a character has been removed.
            return;
        }
        
        var (handlerGroup, _, _, _) = existingCopyAbility is not null
            ? service.GetAbilityActivationCountInformation(existingCopyAbility)
            : (null, null, 1, ResetEvent.None);
        if (existingCopyAbility is not null && handlerGroup is not null)
        {
            // If we are completely removing the ability, we should clear out the activation counts for the handler group,
            // so that it can be re-activated if the ability is re-applied.
            abilityRepository.ResetActivationCountForHandlerGroup(handlerGroup);
        }
        
        // Remove the ability from all repositories and tracking dictionaries.
        abilityRepository.RemoveAbility(grantedAbilityId);
        grantedAbilityTracker.RemoveAllForKey(key);
        appliedEffectTracker.RemovePersistentAbilityInstance(grantedAbilityId);
    }

    private static bool EvaluateTarget(Ability ability, GameCardId? targetCard, GameCharacterId? targetCharacter, Player? targetPlayer, AbilityId? targetAbility)
    {
        // If the ability has no target function, we treat every available target as satisfying the condition.
        // Otherwise, evaluate the target function against the targets.
        return ability.Target is null || ability.Target(ability.AbilityIdentifier, targetCard, targetCharacter, targetPlayer, targetAbility);
    }

    private List<RegisteredAbility> GetActiveRegisteredAbilities(EventProperties? eventProperties = null)
    {
        return abilityRepository.GetContinuousAbilities()
            .Where(ability => IsActive(ability, eventProperties))
            .ToList();
    }

    private bool IsApplicableDespiteImmunity(RegisteredAbility ability, GameCardId card)
    {
        if (ability.Effect is AppliedEffect.ImmuneToEffect || ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Rule))
        {
            // If the ability is an immune to effect, or it has the rule modifier always bypasses immunity.
            // No established ruling covers conflicting immunity effects.
            // We allow immunity effects to bypass one another to prevent circular dependencies, allowing multiple immunity effects to coexist.
            return true;
        }

        // Applied Effects evaluated should inherently be negating-style (prevention) effects, meaning a value of 1 means that it invalidates the ability.
        // Check that all immunities resolve to 0.
        var immuneEffectsForCard = GetAppliedEffectsForCard(card, AppliedEffect.ImmuneToEffect);
        return immuneEffectsForCard.All(a =>
            GetAbilityValue(a, card, null, null, ability.AbilityIdentifier, Reason.None) is null or 0);
    }

    private bool IsApplicableDespiteImmunity(RegisteredAbility ability, GameCharacterId character)
    {
        if (ability.Effect is AppliedEffect.ImmuneToEffect || ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Rule))
        {
            // If the ability is an immune to effect, or it has the rule modifier always bypasses immunity.
            // No established ruling covers conflicting immunity effects.
            // We allow immunity effects to bypass one another to prevent circular dependencies, allowing multiple immunity effects to coexist.
            return true;
        }

        // Applied Effects evaluated should inherently be negating-style (prevention) effects, meaning a value of 1 means that it invalidates the ability.
        // Check that all immunities resolve to 0.
        var immuneEffectsForCard = GetAppliedEffectsForCharacter(character, AppliedEffect.ImmuneToEffect);
        return immuneEffectsForCard.All(a =>
            GetAbilityValue(a, null, character, null, ability.AbilityIdentifier, Reason.None) is null or 0);
    }

    private void RemoveAppliedEffectsByAbility(RegisteredAbility ability)
    {
        var abilityHandler = service.GetHandler(ability);
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field)
            && abilityHandler.IsCharacter
            && CharacterIsRemovedState(abilityHandler.AsCharacter))
        {
            // A removed character keeps its already-applied self effects frozen.
            return;
        }

        if (IsPersistent(ability))
        {
            // If the ability is a persistent ability, we should remove it from the version tracking because it is no longer active.
            appliedEffectTracker.RemovePersistentAbilityInstance(ability.AbilityIdentifier);
        }
        
        // If the ability does not have a field effect, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            var result = abilityHandler.Match(
                card => appliedEffectTracker.RemoveAppliedEffectFromCard(ability.AbilityIdentifier, card),
                character => appliedEffectTracker.RemoveAppliedEffectFromCharacter(ability.AbilityIdentifier, character),
                player => appliedEffectTracker.RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, player));

            if (!result && (ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard) > 0)
            {
                // As the character and the card relationship may have been cleared, we should just completely clear it out.
                RemoveAppliedEffectFromAllCharacters(ability.AbilityIdentifier);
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
                appliedEffectTracker.RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, abilityHandlerPlayer);
            }

            if (ability.TargetLocation.Opponent > Location.Unknown)
            {
                appliedEffectTracker.RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, Player.InvertPlayer(abilityHandlerPlayer));
            }
        }

        // If the ability does not affect a player, find all instances where the ability was applied to a card or character, and remove the ability.
        RemoveAppliedEffectFromAllCards(ability.AbilityIdentifier);
        RemoveAppliedEffectFromAllCharacters(ability.AbilityIdentifier);
    }

    private void RemoveAppliedEffectFromAllCards(AbilityId abilityId)
    {
        // Iterates through all character-based applied effects and removes any instance of the ability.
        foreach (var card in appliedEffectTracker.GetAllCardsWithAppliedEffects())
        {
            appliedEffectTracker.RemoveAppliedEffectFromCard(abilityId, card);
        }
    }

    private void RemoveAppliedEffectFromAllCharacters(AbilityId abilityId)
    {
        // Iterates through all character-based applied effects and removes any instance of the ability.
        foreach (var character in appliedEffectTracker.GetAllCharactersWithAppliedEffects())
        {
            if (CharacterIsRemovedState(character))
            {
                // As the character is removed, we don't want to make changes to it.
                continue;
            }
            
            appliedEffectTracker.RemoveAppliedEffectFromCharacter(abilityId, character);
        }
    }
    
    private void RemoveAbilitiesGrantedBy(RegisteredAbility ability)
    {
        var keysForAbility = grantedAbilityTracker.GetAllKeysFromCopyingAbility(ability.AbilityIdentifier);
        
        // If the character it is assigned to is no longer existing, we can delete (reset) it as it can never be re-activated.
        // If the character exists, but the copying ability is not active, de-activate the copied abilities without resetting them.
        var resolvedHandler = service.GetHandler(ability);
        var reset = !resolvedHandler.IsCharacter || gameCharacterRepository.Get(resolvedHandler.AsCharacter) is null;
        foreach (var key in keysForAbility)
        {
            var fieldIds = grantedAbilityTracker.GetFieldIdsForAbilityKey(key);
            if (reset || (fieldIds.Count > 0 && gameCardRepository.CheckActiveFieldIds(fieldIds).Count() != fieldIds.Count))
            {
                // If the character no longer exists, we want to remove the ability completely.
                // If the ability is a copied ability that is copied from a card that has had its field identifier reset, we should delete it as it can never be re-activated.
                // If the ability is a copied ability that had its copying card's field identifier reset, we should delete it as it can never be re-activated.
                CompletelyRemoveCopiedAbility(key);
            }
            else
            {
                UnregisterGrantedAbility(key);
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
    
    private bool UnregisterGrantedAbility(RegisteredAbility registeredAbility)
    {
        if (registeredAbility.Handler.IsCharacter && gameFieldRepository.GetCharacterLocation(registeredAbility.Handler.AsCharacter).HasFlag(Location.Removed))
        {
            // If the character is removed, we want to freeze all applied effects on it, keeping its state as it was when it was removed.
            // This is the ruling used for [On Deletion] effects, which activate after a character has been removed.
            return false;
        }
        
        return abilityRepository.UnregisterAbility(registeredAbility.AbilityIdentifier);
    }
    
    private bool UnregisterGrantedAbility(GrantedAbilityKey key)
    {
        // If the ability is not registered, we can skip unregistering it.
        var abilityId = grantedAbilityTracker.GetGrantedAbilityByKey(key);
        var registeredAbility = abilityRepository.GetRegisteredAbilityById(abilityId);
        return registeredAbility is not null && UnregisterGrantedAbility(registeredAbility);
    }
}