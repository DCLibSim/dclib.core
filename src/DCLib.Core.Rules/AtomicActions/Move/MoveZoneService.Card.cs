namespace DCLib.Core.Rules.AtomicActions.Move;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Data;
using Data.Types;

internal partial class MoveZoneService
{
    public bool AddCardToCharacterTopCard(GameCard gameCard, GameCharacter gameCharacter)
    {
        var topCard = gameCardRepository.Get(gameCharacter.TopCard)
            ?? throw new NullReferenceException($"Top card {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was invalid.");
        
        // Check that neither card is a Token.
        if ((topCard.CardData.CardType | gameCard.CardData.CardType).HasFlag(CardTypes.Token))
        {
            return false;
        }

        if (!CardCanBeTakenFromItsCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier))
        {
            return false;
        }

        if (gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier).HasFlag(Location.Playing))
        {
            // The character is still being played, so the card only gets added to the character. None of the zone moves or
            // resets happen until the character enters the field, where this call is run again. If another character still
            // holds the card, both hold it until then.
            var addedToPlaying = gameCharacterRepository.AddTopCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId, allowSharedCard: true);
            if (addedToPlaying)
            {
                QueuePlayingOperation(gameCharacter.CharacterIdentifier, () => AddCardToCharacterTopCard(gameCard, gameCharacter));
            }

            return addedToPlaying;
        }

        // If the card is not moving between the same character, then we need to fire off all LeaveZone reset events.
        // A card that was added while the character was playing already belongs to it, but is still in its old zone.
        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        var existingCharacter = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId)?.CharacterIdentifier;
        var alreadyInCharacterZone = (gameFieldRepository.GetCardLocation(gameCard.GlobalId) & characterLocation & Location.Field) != 0;
        if (existingCharacter is null || existingCharacter.Value != gameCharacter.CharacterIdentifier || !alreadyInCharacterZone)
        {
            resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
            gameCardRepository.ResetFieldId(gameCard.GlobalId);
            cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        }

        // Attempt to add the card to the character's top card stack. If this fails, then the card should not be moved, and the character should not be updated.
        // If the card was already added while the character was playing, it is already the top card and the previous top card is the first digivolution card.
        GameCardId? previousTopCard = topCard.GlobalId;
        var alreadyOnTop = gameCharacter.TopCard == gameCard.GlobalId;
        if (alreadyOnTop)
        {
            previousTopCard = gameCharacter.DigivolutionCards.Count > 0 ? gameCharacter.DigivolutionCards[0] : null;
        }

        // If another character holds the card, it lets go of it now, so the card can belong to this one.
        DetachCardFromOtherCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier);
        var result = gameCharacterRepository.AddTopCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId);
        if (!result)
        {
            return false;
        }
        
        // Update the card locations to be the same as the character's location, with the appropriate flags for top card and digivolution card.
        // Don't use the private helper methods, as there are no special rules that would prevent this action.
        if (previousTopCard.HasValue)
        {
            MoveCard(previousTopCard.Value, characterLocation | Location.DigivolutionCard);
        }

        var moved = MoveCard(gameCard.GlobalId, characterLocation | Location.TopCard);
        return moved;
    }
    
    /// <summary>
    /// Moves a card underneath a character's existing digivolution stack and refreshes applied effects.
    /// </summary>
    /// <param name="gameCard">The card to add to the character's stack.</param>
    /// <param name="gameCharacter">The character receiving the card.</param>
    /// <returns>Whether the card was successfully added.</returns>
    public bool AddCardToCharacterBottomDigivolutionCard(GameCard gameCard, GameCharacter gameCharacter)
    {
        var topCard = gameCardRepository.Get(gameCharacter.TopCard)
                      ?? throw new NullReferenceException($"Top card {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was invalid.");

        if ((topCard.CardData.CardType | gameCard.CardData.CardType).HasFlag(CardTypes.Token))
        {
            return false;
        }

        if (!CardCanBeTakenFromItsCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier))
        {
            return false;
        }

        if (gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier).HasFlag(Location.Playing))
        {
            // The character is still being played: only add the card to the character, and run this call again on entering the field.
            // If another character still holds the card, both hold it until then.
            var addedToPlaying = gameCharacterRepository.AddBottomDigivolutionCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId, allowSharedCard: true);
            if (addedToPlaying)
            {
                QueuePlayingOperation(gameCharacter.CharacterIdentifier, () => AddCardToCharacterBottomDigivolutionCard(gameCard, gameCharacter));
            }

            return addedToPlaying;
        }

        // A card that was added while the character was playing already belongs to it, but is still in its old zone.
        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        var existingCharacter = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId)?.CharacterIdentifier;
        var alreadyInCharacterZone = (gameFieldRepository.GetCardLocation(gameCard.GlobalId) & characterLocation & Location.Field) != 0;
        if (existingCharacter is null || existingCharacter.Value != gameCharacter.CharacterIdentifier || !alreadyInCharacterZone)
        {
            resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
            gameCardRepository.ResetFieldId(gameCard.GlobalId);
            cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        }

        DetachCardFromOtherCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier);
        if (!gameCharacterRepository.AddBottomDigivolutionCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId))
        {
            return false;
        }

        var moved = MoveCard(gameCard.GlobalId, characterLocation | Location.DigivolutionCard);
        return moved;
    }
    
    public async Task<int> AddToHand(IEnumerable<GameCard> cardsToReturn, Reason eventReason = Reason.None, CancellationToken cancellationToken = default)
    {
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var compiledReason = (eventReason > Reason.None ? eventReason : reason) | Reason.Deleted;
        var initialEvent = new EventProperties
        {
            EventReason = compiledReason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = cardsToReturn.Select(c => c.GlobalId),
            TargetCharacters = [],
            TargetPlayer = null,
            TriggerEvent = TriggerEvent.ToHand,
        };
        
        cardsToReturn = cardsToReturn
            .Where(CardCanBeRemoved)
            .Where(c => CanCardBeAffectedByAction(c, initialEvent, AppliedEffect.CannotToHand));
        var filteredEvent = initialEvent with { TargetCards = cardsToReturn.Select(c => c.GlobalId).ToList() };
        
        // Trigger interruptive effects and resolve the result of the interruption.
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(filteredEvent, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // As the entire action was cancelled, nothing happens.
            return 0;
        }
        
        if (interruptResult.CancelledOnCards.Count > 0)
        {
            // If some characters were cancelled, then we should only delete the remaining characters.
            cardsToReturn = cardsToReturn.ExceptBy(interruptResult.CancelledOnCards, c => c.GlobalId);
            filteredEvent = filteredEvent with { TargetCards = cardsToReturn.Select(c => c.GlobalId) };
        }
        
        var movedCards = cardsToReturn
            .Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Hand)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token);
        
        // All tokens and cards have been removed from their zone.
        cardsMovedSinceLastStackResolved.AddRange(movedCards.Select(mr => mr.GameCard.GlobalId));
        
        var successfullyMoved = movedCards.Where(mr => mr.MovedResult is MovedStatus.Moved);

        if (successfullyMoved.Any())
        {
            filteredEvent = filteredEvent with { TargetCards = successfullyMoved.Select(c => c.GameCard.GlobalId).ToList() };
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEvent, cancellationToken);
        }

        // Tokens are included as part of the number of cards moved, despite not triggering the event.
        return movedCards.Count();
    }

    /// <summary>
    /// Places a card into its controller's security stack at <paramref name="index"/>.
    /// </summary>
    /// <remarks>
    /// If the card is a character's top card and the character has digivolution cards, the next card becomes the character's top card
    /// and the character stays on the field. A character's only card cannot be moved this way. Fires <see cref="TriggerEvent.SecurityAdded"/>
    /// once the card has moved. No interrupt window is opened yet, so effects cannot replace this move.
    /// </remarks>
    /// <param name="cardsToAdd">The card to place in security.</param>
    /// <param name="eventReason">The reason for the move. If none, the currently activating ability's reason is used.</param>
    /// <param name="index">0 is the top of the stack; a negative number or one past the end is the bottom.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if the card was placed in security.</returns>
        public async Task<int> AddToSecurity(IEnumerable<GameCard> cardsToAdd, Reason eventReason = Reason.None, int index = 0, CancellationToken cancellationToken = default)
    {
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var compiledReason = eventReason > Reason.None ? eventReason : reason;
        var cards = cardsToAdd.ToList();
        var initialEvent = new EventProperties
        {
            EventReason = compiledReason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = cards.Select(c => c.GlobalId).ToList(),
            TargetCharacters = [],
            TargetPlayer = null,
            TriggerEvent = TriggerEvent.SecurityAdded,
        };

        cards = cards
            .Where(CardCanBeRemoved)
            .Where(c => CanCardBeAffectedByAction(c, initialEvent, AppliedEffect.CannotMoveToSecurity))
            .ToList();
        var filteredEvent = initialEvent with { TargetCards = cards.Select(c => c.GlobalId).ToList() };

        // Trigger interruptive effects and resolve the result of the interruption.
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(filteredEvent, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // As the entire action was cancelled, nothing happens.
            return 0;
        }

        if (interruptResult.CancelledOnCards.Count > 0)
        {
            // If some cards were cancelled, then we should only move the remaining cards.
            cards = cards.ExceptBy(interruptResult.CancelledOnCards, c => c.GlobalId).ToList();
            filteredEvent = filteredEvent with { TargetCards = cards.Select(c => c.GlobalId).ToList() };
        }

        var movedCards = cards
            // TODO: Make sure we can move cards to a different zone. 
            .Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Security)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token)
            .ToList();

        // All tokens and cards have been removed from their zone.
        cardsMovedSinceLastStackResolved.AddRange(movedCards.Select(mr => mr.GameCard.GlobalId));

        var successfullyMoved = movedCards.Where(mr => mr.MovedResult is MovedStatus.Moved).ToList();
        if (successfullyMoved.Count > 0)
        {
            filteredEvent = filteredEvent with { TargetCards = successfullyMoved.Select(c => c.GameCard.GlobalId).ToList() };
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEvent, cancellationToken);
        }

        // Tokens are included as part of the number of cards moved, despite not triggering the event.
        return movedCards.Count;
    }
    
    /// <summary>
    /// Creates a token card and places it at a specific location on the field.
    /// </summary>
    /// <param name="player">The player who owns the token.</param>
    /// <param name="card">The card data to create the token from.</param>
    /// <param name="location">The location to place the token.</param>
    /// <returns>The created token's field id.</returns>
    public GameCardId CreateCard(Player player, Card card, Location location)
    {
        var gameCard = gameCardRepository.Add(card, player);
        gameFieldRepository.AddCard(player, gameCard.GlobalId, location);
        return gameCard.GlobalId;
    }

    public int LinkCardsToCharacter(IEnumerable<GameCard> cardsToLink, GameCharacter character)
    {
        // Do not trigger 'when linked' effects because, that should be done via the procedure instead.
        var characterLocation = gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier);
        var count = 0;
        if (characterLocation.HasFlag(Location.Playing))
        {
            // The character is still being played: only link the cards to the character, and run the link again on entering the field.
            foreach (var card in cardsToLink)
            {
                // Token cards cannot be linked. If another character still holds the card, both hold it until the character enters the field.
                if (card.CardData.CardType.HasFlag(CardTypes.Token)
                    || !CardCanBeTakenFromItsCharacter(card.GlobalId, character.CharacterIdentifier)
                    || !gameCharacterRepository.AddLinkedCard(character.CharacterIdentifier, card.GlobalId, allowSharedCard: true))
                {
                    continue;
                }

                var linkedCard = card;
                QueuePlayingOperation(character.CharacterIdentifier, () => LinkCardsToCharacter([linkedCard], character));
                count++;
            }

            return count;
        }

        foreach (var card in cardsToLink)
        {
            // If the card was already linked while the character was playing, moving it detaches it from the character,
            // and it is linked again below.
            var result = MoveCardBetweenZones(card, Location.LinkedCard | characterLocation);
            if (result is MovedStatus.Moved)
            {
                // Only increment the count if the card was moved, and not a Token because Token cards cannot be linked.
                gameCharacterRepository.AddLinkedCard(character.CharacterIdentifier, card.GlobalId);
                count++;
            }
        }

        return count;
    }

    public int TrashCards(IEnumerable<GameCard> cardsToTrash, Reason eventReason = Reason.None)
    {
        var successfullyMoved = cardsToTrash.Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Trash)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token);

        var movedCards = successfullyMoved.Select(mr => mr.GameCard.GlobalId);
        cardsMovedSinceLastStackResolved.AddRange(movedCards);

        return successfullyMoved.Count();

        // TODO: Trigger events fired from sending to trash.
        // TODO: Reset with ResetEvent.LeaveZone for all cards trashed. This must be done *after* triggering effects.
    }
    
    private bool CanCardBeAffectedByAction(GameCard card, EventProperties eventProperties, params AppliedEffect[] appliedEffectsToCheck)
    {
        var appliedEffects = appliedEffectService.GetAppliedEffectsForCard(card.GlobalId, appliedEffectsToCheck);

        // As with characters: these are negating-style effects, where a value of 1 invalidates the action.
        return appliedEffects.All(a =>
        {
            var resolvedValue = appliedEffectService.GetAbilityValue(
                a,
                card.GlobalId,
                null,
                null,
                eventProperties.ReasonAbility,
                eventProperties.EventReason);
            return resolvedValue is null or 0;
        });
    }

    /// <summary>
    /// The same rule <see cref="MoveCardBetweenZones"/> applies: the only card of a character on the field cannot be taken
    /// away from it. Cards that belong to no other character, or to one that is not on the field, can be taken.
    /// </summary>
    private bool CardCanBeTakenFromItsCharacter(GameCardId cardId, GameCharacterId intoCharacterId)
    {
        var owner = gameCharacterRepository.GetCharacterFromCard(cardId);
        if (owner is null || owner.CharacterIdentifier == intoCharacterId)
        {
            return true;
        }

        var onField = (gameFieldRepository.GetCharacterLocation(owner.CharacterIdentifier) & Location.Field) != 0;
        return !(onField && owner.TopCard == cardId && owner.DigivolutionCards.Count == 0);
    }

    /// <summary>
    /// If another character currently owns the card, removes it from that character's stack, the same removal
    /// <see cref="MoveCardBetweenZones"/> makes when it moves a card out of a character.
    /// </summary>
    private void DetachCardFromOtherCharacter(GameCardId cardId, GameCharacterId intoCharacterId)
    {
        var owner = gameCharacterRepository.GetCharacterFromCard(cardId);
        if (owner is null || owner.CharacterIdentifier == intoCharacterId)
        {
            return;
        }

        if (owner.TopCard == cardId)
        {
            gameCharacterRepository.RemoveTopCard(owner.CharacterIdentifier);
        }
        else if (owner.DigivolutionCards.Contains(cardId))
        {
            gameCharacterRepository.RemoveDigivolutionCard(owner.CharacterIdentifier, cardId);
        }
        else if (owner.LinkedCards.Contains(cardId))
        {
            gameCharacterRepository.RemoveLinkedCard(owner.CharacterIdentifier, cardId);
        }
    }

    private bool CardCanBeRemoved(GameCard gameCard)
    {
        var character = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId);
        if (character is null)
        {
            // As it is not attached to a character, it can be moved.
            return true;
        }

        
        // If the card is belonging to a character on the field, that has no digivolution cards. That card cannot be removed.
        return gameCard.GlobalId != character.TopCard || character.DigivolutionCards.Count > 0 ||
               (gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & (Location.Removed | Location.Playing)) != 0;
    }

    /// <summary>
    /// Moves a card between zones.
    /// </summary>
    /// <param name="gameCard">The card to move between zones.</param>
    /// <param name="newLocation">The location to move the card to.</param>
    /// <returns>If the card was successfully moved.</returns>
    private MovedStatus MoveCardBetweenZones(GameCard gameCard, Location newLocation, int? securityIndex = null)
    {
        // If it's a Token, it should be removed from the field instead of moving to a new location.
        // It is still treated as having moved to that zone.
        if (gameCard.CardData.CardType.HasFlag(CardTypes.Token))
        {
            return RemoveCardFromField(gameCard.GlobalId)
                ? MovedStatus.Token
                : MovedStatus.NotMoved;
        }
        
        // If the card is the top card of its stack with no digivolution cards, it cannot be moved.
        var character = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId);
        var characterLocation = character is not null
            // If the character is already removed, the card can be moved and we can ignore any character-specific interactions in this process.
            ? gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & Location.Field
            : (Location?) null;
        if (character?.TopCard == gameCard.GlobalId && character.DigivolutionCards.Count == 0 && characterLocation is not Location.Unknown)
        {
            return MovedStatus.NotMoved;
        }

        // Check that the card was moved, if it wasn't then we couldn't do anything.
        var result = MoveCard(gameCard.GlobalId, newLocation, securityIndex)
            ? MovedStatus.Moved
            : MovedStatus.NotMoved;
        if (result is MovedStatus.NotMoved || character is null)
        {
            return result;
        }

        // If the card currently belongs to a character, we need to remove it from the character.
        if (characterLocation is not Location.Unknown)
        {
            if (character.TopCard == gameCard.GlobalId)
            {
                // As the MoveCharacterOutOfField method does not call this method, it is safe to simply remove the character
                // from the game. As if a character is already removed, this is a repeated call to move the card again.
                gameCharacterRepository.RemoveTopCard(character.CharacterIdentifier);
            }
            else if (character.DigivolutionCards.Contains(gameCard.GlobalId))
            {
                gameCharacterRepository.RemoveDigivolutionCard(character.CharacterIdentifier, gameCard.GlobalId);
            }
            else if (character.LinkedCards.Contains(gameCard.GlobalId))
            {
                gameCharacterRepository.RemoveLinkedCard(character.CharacterIdentifier, gameCard.GlobalId);
            }
        }
        
        // Reset the field identifier and trigger reset events.
        resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
        gameCardRepository.ResetFieldId(gameCard.GlobalId);

        return result;
    }

    private bool MoveCard(GameCardId cardId, Location newLocation, int? securityIndex = null)
    {
        var oldLocation = gameFieldRepository.GetCardLocation(cardId);
        var moved = gameFieldRepository.MoveCard(cardId, newLocation);
        if (!moved)
        {
            return false;
        }

        if (GetZone(oldLocation) != GetZone(newLocation)
            && !gameCardRepository.ResetFieldId(cardId))
        {
            throw new InvalidGameOperationException($"Could not reset the field identifier for card {cardId} after moving it.");
        }

        return true;
    }

    private bool RemoveCardFromField(GameCardId cardId)
    {
        if (!gameFieldRepository.RemoveCard(cardId))
        {
            return false;
        }

        if (!gameCardRepository.ResetFieldId(cardId))
        {
            throw new InvalidGameOperationException($"Could not reset the field identifier for card {cardId} after removing it.");
        }

        return true;
    }
}