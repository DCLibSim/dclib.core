namespace DCLib.Core.Rules.AtomicActions.Move;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Data.Types;

internal partial class MoveZoneService
{
    /// <summary>
    /// Places a whole character under another character: its top card becomes a digivolution card of
    /// <paramref name="into"/>, its bottom cards (digivolution cards and links) are trashed, and the character stops existing.
    /// This is different to moving a card (<see cref="AddCardToCharacterBottomDigivolutionCard"/>), which moves only that card.
    /// The placed character may be on the field or still playing, and <paramref name="into"/> may be too.
    /// </summary>
    /// <param name="character">The character to place under the other one.</param>
    /// <param name="into">The character that receives the top card. It may still be playing.</param>
    /// <param name="index">
    /// Where the placed card goes in the digivolution stack of <paramref name="into"/>: <see cref="FieldIndex.Last"/> (the default)
    /// is the bottom, <see cref="FieldIndex.First"/> is directly under the top card, and any other non-negative number is that
    /// position in the stack (past the end places it at the bottom). Any other negative value throws.
    /// </param>
    /// <returns>Whether the character was placed. False, with nothing changed, if both are the same character or a token is involved.</returns>
    public bool PlaceCharacterAsDigivolutionCard(GameCharacter character, GameCharacter into, int index = FieldIndex.Last)
    {
        if (index < FieldIndex.Last)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be FieldIndex.Last or a position in the stack.");
        }

        if (character.CharacterIdentifier.Equals(into.CharacterIdentifier))
        {
            return false;
        }

        var topCard = gameCardRepository.Get(character.TopCard)
            ?? throw new NullReferenceException($"Top card {character.TopCard} not found for character {character.CharacterIdentifier}. Character was invalid.");
        var intoTopCard = gameCardRepository.Get(into.TopCard)
            ?? throw new NullReferenceException($"Top card {into.TopCard} not found for character {into.CharacterIdentifier}. Character was invalid.");
        if ((topCard.CardData.CardType | intoTopCard.CardData.CardType).HasFlag(CardTypes.Token))
        {
            return false;
        }

        // Only the top card is kept. Everything else the character holds is trashed.
        var bottomCards = character.DigivolutionCards.Concat(character.LinkedCards).ToArray();
        if ((gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & Location.Field) != 0)
        {
            resetService.ResetEventForCharacters([character.CharacterIdentifier], ResetEvent.LeaveZone);
            resetService.ResetEventForCharacters([character.CharacterIdentifier], ResetEvent.LeaveZoneStackResolved);
        }

        // The character stops existing, which also unmaps all of its cards so they can be moved on their own.
        gameCharacterRepository.Remove(character.CharacterIdentifier);
        gameFieldRepository.RemoveCharacter(character.CharacterIdentifier);

        foreach (var cardId in bottomCards)
        {
            TrashCardOfRemovedCharacter(cardId);
        }

        // The character was removed first, so the move did not reset these cards as part of the character leaving.
        resetService.ResetEventForCards(bottomCards, ResetEvent.LeaveZone);

        return AddCardToCharacterDigivolutionCard(topCard, into, index);
    }

    /// <summary>
    /// Discards characters that were created in the <see cref="Location.Playing"/> zone but never entered the field,
    /// because the play was cancelled or failed. Every card that was placed under the character or linked to it is trashed.
    /// The card that was being played returns to its owner's hand without triggering anything, and the character is removed.
    /// </summary>
    /// <param name="characters">The playing characters to discard.</param>
    /// <returns>The number of characters that were discarded.</returns>
    public int DiscardPlayingCharacters(IEnumerable<GameCharacter> characters)
    {
        var discarded = 0;
        foreach (var character in characters.ToArray())
        {
            if (!gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing))
            {
                // Already entered the field or already discarded.
                continue;
            }

            // Rule 7-2-2-11: cards placed under the card being played are trashed.
            foreach (var cardId in character.DigivolutionCards.Concat(character.LinkedCards).ToArray())
            {
                TrashCardOfRemovedCharacter(cardId);
            }

            var topCardLocation = gameFieldRepository.GetCardLocation(character.TopCard);
            if (topCardLocation.HasFlag(Location.Playing))
            {
                // Legacy playing cards already left their zone; return them directly so no [To Hand] effect can see them.
                MoveCard(character.TopCard, Location.Hand);
            }
            else
            {
                // The card has not moved yet, so ending the reveal returns it to its original zone.
                gameFieldRepository.UnrevealCard(character.TopCard);
            }

            gameFieldRepository.RemoveCharacter(character.CharacterIdentifier);
            gameCharacterRepository.Remove(character.CharacterIdentifier);
            discarded++;
        }

        return discarded;
    }

    /// <summary>
    /// Trashes a card that belonged to a character, wherever it currently is.
    /// </summary>
    private void TrashCardOfRemovedCharacter(GameCardId cardId)
    {
        var card = gameCardRepository.Get(cardId);
        if (card is null)
        {
            return;
        }

        if (MoveCardBetweenZones(card, Location.Trash) is MovedStatus.Moved or MovedStatus.Token)
        {
            cardsMovedSinceLastStackResolved.Add(cardId);
        }
    }

    /// <summary>
    /// A method for used for creating and hatching characters from a card, and placing them onto the field.
    /// It doesn't enforce any additional rules beyond the moving of zones.
    /// </summary>
    /// <param name="gameCard">The card to create a character from.</param>
    /// <param name="toField">The player whose field to create the character on.</param>
    /// <param name="location">The location to create the character.</param>
    /// <returns>The character that was created from the card.</returns>
    public GameCharacter CreateCharacter(GameCard gameCard, Player toField, Location location)
    {
        var character = gameCharacterRepository.Create(gameCard.GlobalId);
        gameFieldRepository.AddCharacter(toField, character.CharacterIdentifier, location);
        var card = gameCardRepository.Get(gameCard.GlobalId)
                   ?? throw new InvalidGameStateException($"Card with id {gameCard.GlobalId} not found when creating character {character.CharacterIdentifier}.");
        if (location.HasFlag(Location.Playing))
        {
            // The card being played leaves its zone for the playing zone. It is moved directly, as it is the only card of the character.
            MoveCard(gameCard.GlobalId, Location.Playing | Location.TopCard);
        }
        else
        {
            MoveCardBetweenZones(card, location | Location.TopCard);
            SetDefaultFaceUp(card.GlobalId, location | Location.TopCard);
        }

        cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
        return character;
    }

    /// <summary>
    /// Creates a provisional character for a card play without moving the card from its current zone.
    /// The card is revealed until it moves onto the field or the provisional character is discarded.
    /// </summary>
    /// <param name="gameCard">The card being played.</param>
    /// <param name="toField">The player whose field will hold the provisional character.</param>
    /// <returns>The provisional character.</returns>
    public GameCharacter CreatePlayingCharacter(GameCard gameCard, Player toField)
    {
        var cardLocation = gameFieldRepository.GetCardLocation(gameCard.GlobalId);
        if (cardLocation is Location.Unknown)
        {
            throw new InvalidGameStateException($"Card {gameCard.GlobalId} has no field location while being played.");
        }

        if (!cardLocation.HasFlag(Location.Revealed) && !gameFieldRepository.RevealCard(gameCard.GlobalId))
        {
            throw new InvalidGameStateException($"Card {gameCard.GlobalId} could not be revealed while being played.");
        }

        var character = gameCharacterRepository.CreateProvisional(gameCard.GlobalId);
        gameFieldRepository.AddCharacter(toField, character.CharacterIdentifier, Location.Playing);
        return character;
    }
    
    public int ClearSavedRemovedCharacters()
    {
        var attackState = gameStateRepository.GetAttackState();
        var removedCharacters = gameFieldRepository.ClearRemovedCharacters()
            .Where(RemoveCharacter);
        
        resetService.ResetEventForCharacters(removedCharacters, ResetEvent.LeaveZoneStackResolved);
        resetService.ResetEventForCards(cardsMovedSinceLastStackResolved, ResetEvent.LeaveZoneStackResolved);
        
        return removedCharacters.Count();

        bool RemoveCharacter(GameCharacterId gameCharacterId)
        {
            var result = gameCharacterRepository.Remove(gameCharacterId);
            if (!result || attackState is null)
            {
                // The character has been removed, and the attack state is null so no further action is required.
                return result;
            }

            // Clear out the attack state if either the attacker or target is the character that has been cleaned up.
            // This is to prevent a situation where the attack state is left in an invalid state with a character that no longer exists.
            if (attackState.Attacker == gameCharacterId)
            {
                attackState.Attacker = null;
            }

            if (attackState.Target == gameCharacterId)
            {
                attackState.Target = null;
            }

            return result;
        }
    }

    public async Task<int> DeleteCharacters(IEnumerable<GameCharacter> gameCharacters, Reason eventReason, CancellationToken cancellationToken = default)
    {
        // Build event properties from activating ability
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var compiledReason = (eventReason > Reason.None ? eventReason : reason) | Reason.Deleted;
        var initialEvent = new EventProperties
        {
            EventReason = compiledReason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [],
            TargetCharacters = gameCharacters.Select(c => c.CharacterIdentifier),
            TargetPlayer = null,
            TriggerEvents = [TriggerEvent.Deleted],
        };
        
        // Remove characters that cannot be deleted, leave the field, or are immune to the effect.
        gameCharacters = gameCharacters.Where(c => CanBeAffectedByAction(c, initialEvent, AppliedEffect.CannotDelete, AppliedEffect.CannotLeaveField));
        var filteredEvent = initialEvent with { TargetCharacters = gameCharacters.Select(c => c.CharacterIdentifier).ToList() };
        
        // Trigger interruptive effects and resolve the result of the interruption.
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(filteredEvent, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // As the entire action was cancelled, nothing happens.
            return 0;
        }
        
        if (interruptResult.CancelledOnCharacters.Count > 0)
        {
            // If some characters were cancelled, then we should only delete the remaining characters.
            gameCharacters = gameCharacters.ExceptBy(interruptResult.CancelledOnCharacters, c => c.CharacterIdentifier);
            filteredEvent = filteredEvent with { TargetCharacters = gameCharacters.Select(c => c.CharacterIdentifier) };
        }
        
        // Perform Deletion of the Character(s).
        if (!gameCharacters.Any())
        {
            // No deletions have occurred.
            // TODO: May have to re-check that the characters can be deleted.
            return 0;
        }
        
        var results = await MoveCharactersOutOfField(gameCharacters, Location.Trash, cancellationToken);
        resetService.ResetEventForCharacters(results.Select(c => c.CharacterIdentifier), ResetEvent.LeaveZone);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEvent, cancellationToken);
        return results.Count;
    }

    /// <summary>
    /// Returns whole characters to the hand. Each top card moves to the hand, the rest of its stack and its links are trashed,
    /// and the character leaves the field. This is different to <see cref="AddToHand"/>, which moves only the cards given.
    /// Fires <see cref="TriggerEvent.ToHand"/> with the reason of the move, and <see cref="TriggerEvent.Trashed"/> by rule for the
    /// trashed cards.
    /// </summary>
    /// <param name="gameCharacters">The characters to return.</param>
    /// <param name="eventReason">The reason for the move. If none, the currently activating ability's reason is used.</param>
    /// <param name="cancellationToken">Cancels the interrupt prompts.</param>
    /// <returns>The number of characters returned. A token is removed from the game and is counted.</returns>
    public async Task<int> CharactersToHand(IEnumerable<GameCharacter> gameCharacters, Reason eventReason = Reason.None, CancellationToken cancellationToken = default)
    {
        // Build event properties from activating ability
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var compiledReason = eventReason > Reason.None ? eventReason : reason;
        var characters = gameCharacters.ToList();
        var initialEvent = new EventProperties
        {
            EventReason = compiledReason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [],
            TargetCharacters = characters.Select(c => c.CharacterIdentifier).ToList(),
            TargetPlayer = null,
            TriggerEvents = [TriggerEvent.ToHand],
        };

        // Remove characters that cannot be returned, leave the field, or are immune to the effect.
        characters = characters
            .Where(c => CanBeAffectedByAction(c, initialEvent, AppliedEffect.CannotToHand, AppliedEffect.CannotLeaveField))
            .ToList();
        var filteredEvent = initialEvent with { TargetCharacters = characters.Select(c => c.CharacterIdentifier).ToList() };

        // Trigger interruptive effects and resolve the result of the interruption.
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(filteredEvent, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // As the entire action was cancelled, nothing happens.
            return 0;
        }

        if (interruptResult.CancelledOnCharacters.Count > 0)
        {
            // If some characters were cancelled, then we should only return the remaining characters.
            characters = characters.ExceptBy(interruptResult.CancelledOnCharacters, c => c.CharacterIdentifier).ToList();
            filteredEvent = filteredEvent with { TargetCharacters = characters.Select(c => c.CharacterIdentifier).ToList() };
        }

        if (characters.Count == 0)
        {
            return 0;
        }

        var results = await MoveCharactersOutOfField(characters, Location.Hand, cancellationToken);
        resetService.ResetEventForCharacters(results.Select(c => c.CharacterIdentifier), ResetEvent.LeaveZone);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEvent, cancellationToken);
        return results.Count;
    }

    /// <summary>
    /// Trashes whole characters by rule, such as those that are no longer valid. No interrupt window is opened and
    /// <see cref="TriggerEvent.Deleted"/> is not fired.
    /// </summary>
    /// <param name="characters">The characters to trash.</param>
    /// <param name="cancellationToken">Cancels the triggering of abilities.</param>
    /// <returns>The number of characters trashed.</returns>
    public async Task<int> TrashCharacters(IEnumerable<GameCharacter> characters, CancellationToken cancellationToken = default) =>
        (await MoveCharactersOutOfField(characters, Location.Trash, cancellationToken)).Count;
    
    private bool CanBeAffectedByAction(GameCharacter c, EventProperties eventProperties, params AppliedEffect[] additionalAppliedEffects)
    {
        // Check that the character has no applied effects that would prevent a Deletion from happening.
        if (eventProperties.EventReason.HasFlag(Reason.Effect))
        {
            additionalAppliedEffects = [.. additionalAppliedEffects, AppliedEffect.ImmuneToEffect];
        }
        
        var appliedEffects = appliedEffectService.GetAppliedEffectsForCharacter(
            c.CharacterIdentifier,
            additionalAppliedEffects);
        
        // The listed applied effects evaluated should inherently be negating-style (prevention) effects, meaning a value of 1 means that it invalidates the action.
        // If there are no elements, or all elements evaluate to 0 (ignored by effect) then the action is allowed.
        return !appliedEffects.Any() || appliedEffects.All(a =>
        {
            var resolvedValue = appliedEffectService.GetAbilityValue(
                a,
                null,
                c.CharacterIdentifier,
                null,
                eventProperties.ReasonAbility,
                eventProperties.EventReason);
            return resolvedValue is null or 0;
        });
    }

    /// <summary>
    /// Merges one character into another, as one step of DNA Digivolution. The other character leaves the field and its cards go under the
    /// character it merges into.
    /// </summary>
    /// <remarks>
    /// The other character leaving the field is treated like any other character leaving: effects that stop it leaving the field apply,
    /// interrupting abilities can stop it, and its LeaveZone effects are reset. The resulting stack, top to bottom, is the cards the
    /// character already has, then the other character's top card and digivolution cards in their existing order. The other character's
    /// linked cards are linked to the character. This does not pay a cost, check a requirement, or raise an event, and it does not change
    /// whether the character is suspended.
    /// </remarks>
    /// <param name="into">The character that the other one merges into.</param>
    /// <param name="other">The character that leaves the field, whose cards are added under the first.</param>
    /// <param name="cancellationToken">Cancels the interrupt prompts.</param>
    /// <returns>True if merged. False, with nothing changed, if the characters are the same, either has a token, or the other character could not leave the field.</returns>
    public async Task<bool> MergeCharacters(GameCharacter into, GameCharacter other, CancellationToken cancellationToken = default)
    {
        if (into.CharacterIdentifier.Equals(other.CharacterIdentifier))
        {
            return false;
        }

        foreach (var cardId in into.AllCards.Concat(other.AllCards))
        {
            var card = gameCardRepository.Get(cardId);
            if (card is null || card.CardData.CardType.HasFlag(CardTypes.Token))
            {
                return false;
            }
        }

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var leaveEvent = new EventProperties
        {
            EventReason = reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [],
            TargetCharacters = [other.CharacterIdentifier],
            TargetPlayer = null,
            TriggerEvents = [TriggerEvent.None],
        };

        if (!CanBeAffectedByAction(other, leaveEvent, AppliedEffect.CannotLeaveField))
        {
            return false;
        }

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(leaveEvent, cancellationToken);
        if (interruptResult.CancelAction || interruptResult.CancelledOnCharacters.Contains(other.CharacterIdentifier))
        {
            return false;
        }

        // Interrupts may have changed the stacks, so read both characters again.
        var survivor = gameCharacterRepository.Get(into.CharacterIdentifier);
        var leaving = gameCharacterRepository.Get(other.CharacterIdentifier);
        if (survivor is null || leaving is null)
        {
            return false;
        }

        var stack = new List<GameCardId> { leaving.TopCard };
        stack.AddRange(leaving.DigivolutionCards);
        var linked = leaving.LinkedCards.ToList();

        resetService.ResetEventForCharacters([leaving.CharacterIdentifier], ResetEvent.LeaveZone);
        resetService.ResetEventForCharacters([leaving.CharacterIdentifier], ResetEvent.LeaveZoneStackResolved);

        // Unmaps all of the leaving character's cards, so they can be added to the survivor.
        gameCharacterRepository.Remove(leaving.CharacterIdentifier);
        gameFieldRepository.RemoveCharacter(leaving.CharacterIdentifier);

        foreach (var cardId in stack)
        {
            AddCardToCharacterBottomDigivolutionCard(gameCardRepository.Get(cardId)!, survivor);
        }

        foreach (var cardId in linked)
        {
            gameCharacterRepository.AddLinkedCard(survivor.CharacterIdentifier, cardId);
        }

        return true;
    }

    /// <summary>
    /// Links one character to another. The other character leaves the field, its digivolution cards and link cards are trashed, and its
    /// top card becomes a link card of the first.
    /// </summary>
    /// <remarks>
    /// Like <see cref="MergeCharacters"/>, the other character leaving the field is treated like any other character leaving. This does not
    /// pay a cost, check a requirement, or raise an event.
    /// </remarks>
    /// <param name="into">The character that receives the link.</param>
    /// <param name="other">The character that leaves the field and becomes a link card.</param>
    /// <param name="cancellationToken">Cancels the interrupt prompts.</param>
    /// <returns>True if linked. False, with nothing changed, if the characters are the same, the other is a token, or it could not leave the field.</returns>
    public async Task<bool> LinkCharacterToCharacter(GameCharacter into, GameCharacter other, CancellationToken cancellationToken = default)
    {
        var topCard = gameCardRepository.Get(other.TopCard);
        if (into.CharacterIdentifier.Equals(other.CharacterIdentifier)
            || topCard is null
            || topCard.CardData.CardType.HasFlag(CardTypes.Token))
        {
            return false;
        }

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var leaveEvent = new EventProperties
        {
            EventReason = reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [],
            TargetCharacters = [other.CharacterIdentifier],
            TargetPlayer = null,
            TriggerEvents = [TriggerEvent.None],
        };

        if (!CanBeAffectedByAction(other, leaveEvent, AppliedEffect.CannotLeaveField))
        {
            return false;
        }

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(leaveEvent, cancellationToken);
        if (interruptResult.CancelAction || interruptResult.CancelledOnCharacters.Contains(other.CharacterIdentifier))
        {
            return false;
        }

        var underneath = other.DigivolutionCards.Concat(other.LinkedCards).Select(id => gameCardRepository.Get(id)!).ToList();
        TrashCards(underneath, Reason.Rule);

        resetService.ResetEventForCharacters([other.CharacterIdentifier], ResetEvent.LeaveZone);
        resetService.ResetEventForCharacters([other.CharacterIdentifier], ResetEvent.LeaveZoneStackResolved);
        gameCharacterRepository.Remove(other.CharacterIdentifier);
        gameFieldRepository.RemoveCharacter(other.CharacterIdentifier);

        return LinkCardsToCharacter([topCard], into) == 1;
    }

    /// <summary>
    /// Moves a character between the battle area and breeding area, including its stack, and refreshes applied effects.
    /// </summary>
    /// <param name="gameCharacter">The character to move.</param>
    /// <param name="newLocation">The destination field location.</param>
    /// <returns>Whether the character was successfully moved.</returns>
    public bool MoveCharacterBetweenField(GameCharacter gameCharacter, Location newLocation)
    {
        // Make sure that newLocation is either the battle area or breeding area, as those are the only two valid locations for this method.
        newLocation &= Location.Field;
        var wasPlaying = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier).HasFlag(Location.Playing);
        var result = gameFieldRepository.MoveCharacter(gameCharacter.CharacterIdentifier, newLocation);
        
        // If the character wasn't moved, then the rest of the cards in the stack should not be moved either.
        if (!result)
        {
            return result;
        }

        if (wasPlaying)
        {
            TakePlayedCard(gameCharacter);
        }

        // Update all cards as part of the Game Character's stack as well, as they are considered to be moving with the character.
        // Update the location of the top card.
        MoveCard(gameCharacter.TopCard, newLocation | Location.TopCard);
            
        // Update the location of the digivolution cards.
        foreach (var card in gameCharacter.DigivolutionCards)
        {
            MoveCard(card, newLocation | Location.DigivolutionCard);
        }
            
        // Update the location of the linked cards.
        foreach (var card in gameCharacter.LinkedCards)
        {
            MoveCard(card, newLocation | Location.LinkedCard);
        }

        if (wasPlaying)
        {
            cardsMovedSinceLastStackResolved.Add(gameCharacter.TopCard);
            resetService.ResetEventForCards([gameCharacter.TopCard], ResetEvent.LeaveZone);
        }

        return result;
    }

    /// <summary>
    /// Makes the character that has just been played the holder of its top card. A card played from a character on the field is
    /// taken out of that character's stack. A removed character keeps its record of the card.
    /// </summary>
    private void TakePlayedCard(GameCharacter character)
    {
        var owner = gameCharacterRepository.GetCharacterFromCard(character.TopCard);
        if (owner is not null
            && owner.CharacterIdentifier != character.CharacterIdentifier
            && (gameFieldRepository.GetCharacterLocation(owner.CharacterIdentifier) & (Location.Field | Location.Playing)) != 0)
        {
            DetachCardFromOtherCharacter(character.TopCard, character.CharacterIdentifier);
        }

        gameCharacterRepository.ClaimTopCard(character.CharacterIdentifier);
    }

    /// <summary>
    /// Whether the card is the top card of a character on the field. Such a card is already in play.
    /// </summary>
    /// <param name="cardId">The card to check.</param>
    public bool IsTopCardOnField(GameCardId cardId)
    {
        var character = gameCharacterRepository.GetCharacterFromCard(cardId);
        return character?.TopCard == cardId
               && (gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & Location.Field) != 0;
    }

    /// <summary>
    /// Moves characters out of the battle area or breeding area: each top card goes to <paramref name="newLocation"/> and the cards
    /// under it are trashed. Once all the characters have moved, every card that went to the trash, top cards included, fires a single
    /// <see cref="TriggerEvent.Trashed"/> by rule, because they leave at the same time.
    /// </summary>
    /// <param name="gameCharacters">The characters to move.</param>
    /// <param name="newLocation">Where the top cards go.</param>
    /// <param name="cancellationToken">Cancels the triggering of abilities.</param>
    /// <returns>The characters whose top card was moved, or removed if it is a token.</returns>
    private async Task<List<GameCharacter>> MoveCharactersOutOfField(
        IEnumerable<GameCharacter> gameCharacters,
        Location newLocation,
        CancellationToken cancellationToken)
    {
        var movedCharacters = new List<GameCharacter>();
        var trashedCards = new List<GameCardId>();
        foreach (var gameCharacter in gameCharacters.ToList())
        {
            // Move the top card to the designated zone first.
            var topCard = gameCardRepository.Get(gameCharacter.TopCard)
                ?? throw new NullReferenceException($"Top card with id {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was in an invalid state.");

            // If the top card is a token, then we should remove it from the game instead of moving it to the new location.
            var isToken = topCard.CardData.CardType.HasFlag(CardTypes.Token);
            var topCardMoved = isToken
                ? RemoveCardFromField(topCard.GlobalId)
                : MoveCard(topCard.GlobalId, newLocation);

            // If it wasn't removed or moved, then the character is still considered to not have moved, and the rest of the cards in the stack should not be moved either.
            if (!topCardMoved)
            {
                continue;
            }

            // Move the character to a limbo zone, so we can save the state of the character until we clean it up
            // before reaching an open game state.
            var newCharacterLocation = isToken ? Location.Removed : Location.Removed | newLocation;
            gameFieldRepository.MoveCharacter(gameCharacter.CharacterIdentifier, newCharacterLocation);
            if (!isToken && newLocation == Location.Trash)
            {
                trashedCards.Add(topCard.GlobalId);
            }

            // Trash all other cards in the stack. The top card has already been moved.
            foreach (var cardId in gameCharacter.AllCards.Where(id => id != topCard.GlobalId).ToArray())
            {
                var gameCard = gameCardRepository.Get(cardId)
                    ?? throw new NullReferenceException($"Card with id {cardId} not found for character {gameCharacter.CharacterIdentifier}.");

                // A token is removed from the game rather than reaching the trash, so it is not counted as trashed.
                if (MoveCardBetweenZones(gameCard, Location.Trash) is MovedStatus.Moved)
                {
                    trashedCards.Add(cardId);
                }
            }

            movedCharacters.Add(gameCharacter);
        }

        if (trashedCards.Count > 0)
        {
            // Reaching the trash this way is by rule, whatever moved the character, so no reason ability or player is passed on.
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                EventReason = Reason.Rule,
                TargetCards = trashedCards,
                TargetCharacters = [],
                TargetPlayer = null,
                TriggerEvents = [TriggerEvent.Trashed],
            }, cancellationToken);
        }

        return movedCharacters;
    }

    /// <summary>
    /// Moves a single character out of the battle area or breeding area. See <see cref="MoveCharactersOutOfField"/>.
    /// </summary>
    /// <param name="gameCharacter">The character to move.</param>
    /// <param name="newLocation">Where the top card goes.</param>
    /// <param name="cancellationToken">Cancels the triggering of abilities.</param>
    /// <returns>Whether the top card was moved, or removed if it is a token.</returns>
    private async Task<bool> MoveCharacterOutOfField(GameCharacter gameCharacter, Location newLocation, CancellationToken cancellationToken) =>
        (await MoveCharactersOutOfField([gameCharacter], newLocation, cancellationToken)).Count > 0;
}
