namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect;

using Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.EffectFlagRepository.Models;
using Models;

/// <summary>
/// The copying half of the <see cref="AppliedEffectService"/>: abilities copied onto characters by the Grant and Duplicate effects of continuous abilities.
/// The lifecycle (when copying and removal run) is still orchestrated by <c>UpdateAppliedEffects</c>.
/// </summary>
internal sealed partial class AppliedEffectService
{
    private readonly GrantedAbilityTracker grantedAbilityTracker = new();

    private void AddCopiedAbilitiesByAbility(RegisteredAbility ability)
    {
        if (ability.Effect is AppliedEffect.DuplicateAsStackAbility)
        {
            DuplicateAbilitiesOntoCharacter(ability);
        }
        else
        {
            GrantAbilityToTargetedCharacters(ability);
        }
    }

    private void CompletelyRemoveCopiedAbility(GrantedAbilityKey key)
    {
        // Completely remove the ability, and not just unregister the ability, as the ability will never be re-activated if the copying ability is no longer active.
        var grantedAbilityId = grantedAbilityTracker.GetGrantedAbilityByKey(key);
        var existingCopyAbility = abilityRepository.GetRegisteredAbilityById(grantedAbilityId);

        AbilityHandler? handler = existingCopyAbility is not null
            ? service.GetHandler(existingCopyAbility)
            : null;
        if (handler is not null && handler.Value.IsCharacter && CharacterIsRemovedState(handler.Value.AsCharacter))
        {
            // If the character is removed, we want to freeze all applied effects on it, keeping its state as it was when it was removed.
            // This is the ruling used for [On Deletion] effects, which activate after a character has been removed.
            return;
        }
        
        // If we are completely removing the ability, we should clear out the activation counts for the handler group,
        // so that it can be re-activated if the ability is re-applied.
        // This is done without the registered ability, as the ability may be unregistered (de-activated, or the character is immune) and has no handler.
        // The handler group only exists for abilities with an activation limit that is not shared globally (see GetAbilityActivationCountInformation).
        if (grantedAbilityTracker.TryGetRegisteredHandler(key, out var registeredHandler)
            && abilityRepository.GetAbilityById(grantedAbilityId)?.ActivationLimit is { } activationLimit
            && string.IsNullOrWhiteSpace(activationLimit.SetId))
        {
            abilityRepository.ResetActivationCountForHandlerGroup(new HandlerEffectGroup(registeredHandler, activationLimit.Group));
        }
        
        // Remove the ability from all repositories and tracking dictionaries.
        abilityRepository.RemoveAbility(grantedAbilityId);
        grantedAbilityTracker.RemoveAllForKey(key);
        appliedEffectTracker.RemovePersistentAbilityInstance(grantedAbilityId);
    }

    private void CopyAbilityToCharacter(GameCharacterId character,
        AbilityId copiedAbility,
        RegisteredAbility copier,
        AbilityTypeModifier? newModifier = null,
        AbilityHandler? handler = null,
        List<CardFieldId>? associatedFieldIds = null,
        int copyIndex = 0)
    {
        if (CharacterIsRemovedState(character))
        {
            // If the character is removed, we want to freeze all applied effects on it, keeping its state as it was when it was removed.
            return;
        }

        var key = new GrantedAbilityKey(character, copier.AbilityIdentifier, copiedAbility, copyIndex);

        // The ability is still granted when the character is immune to the effect granting it, but it is not registered (active).
        // This keeps the same ability instance for the key, whether or not the immunity applies. The immunity is checked against the character
        // receiving the ability, even when the ability is registered to a card instead (duplicated abilities).
        var isImmune = !IsApplicableDespiteImmunity(copier, character);

        if (!grantedAbilityTracker.TryGetGrantedAbilityByKey(key, out var grantedAbility))
        {
            grantedAbility = CreateCopiedAbility(key, copiedAbility, copier, newModifier, associatedFieldIds);
        }
        else
        {
            UpdateDuplicatedTypeModifier(grantedAbility, copier, newModifier);
        }

        SyncCopiedAbilityRegistration(key, grantedAbility, isImmune, handler ?? character);
    }

    private AbilityId CreateCopiedAbility(
        GrantedAbilityKey key,
        AbilityId copiedAbility,
        RegisteredAbility copier,
        AbilityTypeModifier? newModifier,
        List<CardFieldId>? associatedFieldIds)
    {
        // The ability had not been granted yet, so we need to clone the ability.
        // The source handler should be the same handler as the copying handler because this is an effect that is actively applying to the character.
        var grantedAbility = abilityRepository.CloneAbility(copiedAbility, service.GetHandler(copier));
        if (newModifier is not null)
        {
            abilityRepository.SetAbilityTypeModifier(grantedAbility, newModifier.Value);
        }

        var oldAbility = grantedAbilityTracker.AddGrantedAbility(key, grantedAbility, associatedFieldIds);
        if (oldAbility.HasValue)
        {
            // If a value was returned, this is because there was an old value that needs to be cleared.
            abilityRepository.RemoveAbility(oldAbility.Value);
        }

        return grantedAbility;
    }

    private void DuplicateAbilitiesOntoCharacter(RegisteredAbility ability)
    {
        var character = service.GetHandler(ability).AsCharacter;
        var abilitiesToCopy = GetTargetsForDuplicationAbility(ability, character);

        var copiedAbilityIds = abilitiesToCopy
            .Select(a => a.Ability.AbilityIdentifier)
            .ToHashSet();
        RemoveDuplicatesNoLongerCopied(ability, character, copiedAbilityIds);

        foreach (var (cardToCopyFrom, abilityToCopy) in abilitiesToCopy)
        {
            DuplicateAbility(ability, character, cardToCopyFrom, abilityToCopy);
        }
    }

    private void DuplicateAbility(RegisteredAbility ability, GameCharacterId character, GameCard cardToCopyFrom, RegisteredAbility abilityToCopy)
    {
        var copiedAbilityFieldIds = GetFieldIdsForDuplication(ability, cardToCopyFrom);

        var key = new GrantedAbilityKey(character, ability.AbilityIdentifier, abilityToCopy.AbilityIdentifier);
        var fieldIds = grantedAbilityTracker.GetFieldIdsForAbilityKey(key);
        if (fieldIds.Count > 0 && !fieldIds.SequenceEqual(copiedAbilityFieldIds))
        {
            // If the field identifiers don't match to what our expected field identifiers are.
            // We need to completely remove the copied ability as all new reactivations are considered completely new abilities with new identifiers.
            CompletelyRemoveCopiedAbility(key);
        }

        var newTypeModifier = GetTypeModifierForDuplicateAbility(character, cardToCopyFrom, abilityToCopy);
        CopyAbilityToCharacter(character, abilityToCopy.AbilityIdentifier, ability, newTypeModifier, cardToCopyFrom.GlobalId, copiedAbilityFieldIds);
    }

    private List<CardFieldId> GetFieldIdsForDuplication(RegisteredAbility ability, GameCard cardToCopyFrom)
    {
        // For copied abilities, if the source ability is from a card (direct source, not queried from ability service handler).
        List<CardFieldId> copiedAbilityFieldIds = [cardToCopyFrom.FieldId];
        if (ability.Handler.IsCard && gameCardRepository.Get(ability.Handler.AsCard)?.FieldId is { } copiedCardFieldId)
        {
            copiedAbilityFieldIds.Add(copiedCardFieldId);
        }

        return copiedAbilityFieldIds;
    }
    
    private GameCharacter[] GetHandlersToCopyTo(RegisteredAbility ability)
    {
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            // Only Field modified effects can target multiple characters at once.
            return
            [
                .. queryFieldService.GetMatchingCharacters(
                    referencePlayer: service.GetHandlerPlayer(ability),
                    locationSelf: ability.TargetLocation.Owner,
                    locationOpponent: ability.TargetLocation.Opponent,
                    filter: character => EvaluateTarget(ability, null, character.CharacterIdentifier, null, null))
            ];
        }

        // Without the Field modifier an ability only grants to its own handler.
        var handler = service.GetHandler(ability);
        if (!handler.IsCharacter)
        {
            // For now, we don't want to enable or handle granting abilities to cards or players.
            return [];
        }

        var character = gameCharacterRepository.Get(handler.AsCharacter)
            ?? throw new InvalidGameStateException("Ability is registered to a non-existent character without being reset."); 
        return
        [
            character
        ];
    }

    private List<(GameCard Card, RegisteredAbility Ability)> GetTargetsForDuplicationAbility(RegisteredAbility ability, GameCharacterId character)
    {
        bool IsTargeted(GameCard card) => EvaluateTarget(ability, card.GlobalId, null, null, null);
        var cardsToCopyFrom = ability.AbilityTypeModifier is AbilityTypeModifier.Field
            ? queryFieldService.GetMatchingCardsForAppliedEffects(
                referencePlayer: service.GetHandlerPlayer(ability),
                locationSelf: ability.TargetLocation.Owner,
                locationOpponent: ability.TargetLocation.Opponent,
                filter: IsTargeted)
            : queryFieldService.GetCardsFromStack(
                gameCharacterId: character,
                stackLocation: ability.TargetLocation.Owner,
                filter: IsTargeted);

        // Get all abilities from the target cards with the 'Character' modifier and registered to those cards.
        // These abilities should be changed to have no modifier, and be registered to the character.
        return cardsToCopyFrom
            .SelectMany(card => abilityRepository.GetAbilitiesRegisteredToOriginalHandler(card.GlobalId)
                // If the ability evaluates to null because it has no ability function, then the ability will always be copied.
                .Where(a  => (GetAbilityValue(ability, card.GlobalId, character, null, a.AbilityIdentifier, Reason.None) ?? 1) > 0)
                .Select(a => (Card: card, Ability: a)))
            .Where(a => (a.Ability.Location & ability.Location & Location.Field) > 0)
            .Where(a => a.Ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Character))
            .ToList();
    }

    private AbilityTypeModifier GetTypeModifierForDuplicateAbility(GameCharacterId character, GameCard cardToCopyFrom, RegisteredAbility abilityToCopy)
    {
        // As we are registering the abilities, as a duplicate copy to the card we're copying from rather than to the character itself.
        // This is done so that the activation count limit is tied to the card we are copying from.
        var newCharacterTypeModifier = (gameFieldRepository.GetCardLocation(cardToCopyFrom.GlobalId) & Location.Character) switch
        {
            Location.TopCard => AbilityTypeModifier.Character,
            Location.DigivolutionCard => AbilityTypeModifier.Inherited,
            Location.LinkedCard => AbilityTypeModifier.Link,
            _ => throw new ArgumentOutOfRangeException(nameof(cardToCopyFrom),
                $"Card '{cardToCopyFrom.GlobalId}' is not in a valid location to copy its ability '{abilityToCopy.AbilityIdentifier}' to character '{character}'.")
        };
        return (abilityToCopy.AbilityTypeModifier & ~AbilityTypeModifier.Character) | newCharacterTypeModifier | AbilityTypeModifier.Granted;
    }

    private void GrantAbilityToTargetedCharacters(RegisteredAbility ability)
    {
        var characters = GetHandlersToCopyTo(ability);
        if (characters.Length is 0)
        {
            // There are no targets to register to, so we can just skip it.
            return;
        }

        if (!ability.LabelObject.TryGet<AbilityId>(out var abilityToCopy))
        {
            // If an ability was not assigned to the ability, it's an invalid operation.
            // However, we can return normally here and not throw an exception.
            return;
        }

        if (abilityRepository.GetAbilityById(abilityToCopy) == null)
        {
            throw new InvalidGameStateException($"Ability '{abilityToCopy}' was not found.");
        }

        var newTypeModifier = abilityRepository.GetAbilityTypeModifier(abilityToCopy) | AbilityTypeModifier.Granted;
        foreach (var character in characters)
        {
            // The value of the granting ability is the number of copies each character receives. An ability without a Value function grants one.
            var copies = Math.Max(
                GetAbilityValue(ability, null, character.CharacterIdentifier, null, abilityToCopy, Reason.None) ?? 1,
                0);
            for (var copyIndex = 0; copyIndex < copies; copyIndex++)
            {
                CopyAbilityToCharacter(character.CharacterIdentifier, abilityToCopy, ability, newTypeModifier, copyIndex: copyIndex);
            }

            UnregisterSurplusGrantedCopies(ability, character.CharacterIdentifier, copies);
        }
    }

    private void RemoveAbilitiesCopiedBy(RegisteredAbility ability)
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
                UnregisterCopiedAbility(key);
            }
        }
    }

    private void RemoveDuplicatesNoLongerCopied(RegisteredAbility ability, GameCharacterId character, HashSet<AbilityId> copiedAbilityIds)
    {
        var existingCopies = grantedAbilityTracker.GetAllGrantedAbilityKeys()
            .Where(key => key.CharacterRegisteredTo == character
                          && key.CopyingAbility == ability.AbilityIdentifier
                          && !copiedAbilityIds.Contains(key.SourceAbility))
            .ToList();
        foreach (var existingCopy in existingCopies)
        {
            var fieldIds = grantedAbilityTracker.GetFieldIdsForAbilityKey(existingCopy);
            if (fieldIds.Count > 0 && gameCardRepository.CheckActiveFieldIds(fieldIds).Count() != fieldIds.Count)
            {
                // If one of the card(s) have moved zone(s), remove the ability completely.
                CompletelyRemoveCopiedAbility(existingCopy);
            }
            else
            {
                UnregisterCopiedAbility(existingCopy);
            }
        }
    }

    private void UnregisterSurplusGrantedCopies(RegisteredAbility ability, GameCharacterId character, int copies)
    {
        // Copies above the current value are de-activated rather than removed, so the same instances return if the value rises again.
        var surplusCopies = grantedAbilityTracker.GetAllGrantedAbilityKeys()
            .Where(key => key.CharacterRegisteredTo == character
                          && key.CopyingAbility == ability.AbilityIdentifier
                          && key.CopyIndex >= copies)
            .ToList();
        foreach (var surplusCopy in surplusCopies)
        {
            UnregisterCopiedAbility(surplusCopy);
        }
    }

    private void SyncCopiedAbilityRegistration(GrantedAbilityKey key, AbilityId grantedAbility, bool isImmune, AbilityHandler registerTo)
    {
        // Make sure the ability is only registered while the character is not immune. Nothing changes if it already is in the right state.
        var registered = abilityRepository.GetRegisteredAbilityById(grantedAbility);
        if (isImmune)
        {
            // If the character is immune to the copying ability's effects, we create the ability but leave it unregistered.
            if (registered is not null)
            {
                UnregisterCopiedAbility(registered);
            }

            return;
        }

        if (registered is not null)
        {
            // If the ability is already registered, we don't need to do anything.
            return;
        }

        abilityRepository.RegisterAbility(grantedAbility, registerTo);

        // An unregistered ability no longer has a handler, so keep track of it for when its activation counts need to be reset.
        grantedAbilityTracker.SetRegisteredHandler(key, registerTo);
    }

    private bool UnregisterCopiedAbility(RegisteredAbility registeredAbility)
    {
        if (registeredAbility.Handler.IsCharacter && CharacterIsRemovedState(registeredAbility.Handler.AsCharacter))
        {
            // If the character is removed, we want to freeze all applied effects on it, keeping its state as it was when it was removed.
            // This is the ruling used for [On Deletion] effects, which activate after a character has been removed.
            return false;
        }
        
        return abilityRepository.UnregisterAbility(registeredAbility.AbilityIdentifier);
    }

    private bool UnregisterCopiedAbility(GrantedAbilityKey key)
    {
        // If the ability is not registered, we can skip unregistering it.
        var abilityId = grantedAbilityTracker.GetGrantedAbilityByKey(key);
        var registeredAbility = abilityRepository.GetRegisteredAbilityById(abilityId);
        return registeredAbility is not null && UnregisterCopiedAbility(registeredAbility);
    }

    private void UpdateDuplicatedTypeModifier(AbilityId grantedAbility, RegisteredAbility copier, AbilityTypeModifier? newModifier)
    {
        // If an effect is granting the ability and not duplicating, then we don't need to do anything because the type modifier will not change.
        if (copier.Effect is not AppliedEffect.DuplicateAsStackAbility
            || newModifier is null
            || newModifier == abilityRepository.GetAbilityTypeModifier(grantedAbility))
        {
            return;
        }

        // Unregister the ability (if it is registered) so that we can update the type modifier with the new value before it is registered again.
        if (abilityRepository.GetRegisteredAbilityById(grantedAbility) is { } registeredAbility && !UnregisterCopiedAbility(registeredAbility))
        {
            throw new InvalidGameOperationException($"Could not unregister duplicated ability '{grantedAbility}' before updating its type modifier.");
        }

        abilityRepository.SetAbilityTypeModifier(grantedAbility, newModifier.Value);
    }
}
