namespace DCLib.Core.Rules.AtomicActions.Move;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Data;
using Data.Types;
using Repositories.GameFieldRepository.Models;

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

        // Moving a card moves only that card, so the only card of another character cannot be taken.
        if (!CardCanBeTakenFromItsCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier))
        {
            return false;
        }

        // If the card is not moving between the same character, it is reset as it leaves its zone, and any other character holding it lets go of it.
        DetachCardFromOtherCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier);

        // Attempt to add the card to the character's top card stack. If this fails, then the card should not be moved, and the character should not be updated.
        var result = gameCharacterRepository.AddTopCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId);
        if (!result)
        {
            return false;
        }
        
        // Update the card locations to be the same as the character's location, with the appropriate flags for top card and digivolution card.
        // Don't use the private helper methods, as there are no special rules that would prevent this action.
        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        MoveCard(topCard.GlobalId, characterLocation | Location.DigivolutionCard);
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
        return AddCardToCharacterDigivolutionCard(gameCard, gameCharacter, FieldIndex.Last);
    }

    /// <summary>
    /// Moves a single card into a character's digivolution stack at the given position. Only that card moves.
    /// </summary>
    /// <param name="gameCard">The card to add to the character's stack.</param>
    /// <param name="gameCharacter">The character receiving the card.</param>
    /// <param name="index">
    /// Where in the digivolution stack the card goes: <see cref="FieldIndex.First"/> (0) is directly under the top card,
    /// <see cref="FieldIndex.Last"/> (-1) is the bottom, and any other non-negative number is that position in the stack
    /// (positions past the end place it at the bottom).
    /// </param>
    /// <returns>Whether the card was successfully added.</returns>
    public bool AddCardToCharacterDigivolutionCard(GameCard gameCard, GameCharacter gameCharacter, int index = FieldIndex.Last)
    {
        if (index < FieldIndex.Last)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be FieldIndex.Last or a position in the stack.");
        }

        var topCard = gameCardRepository.Get(gameCharacter.TopCard)
                      ?? throw new NullReferenceException($"Top card {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was invalid.");

        if ((topCard.CardData.CardType | gameCard.CardData.CardType).HasFlag(CardTypes.Token))
        {
            return false;
        }

        // Moving a card moves only that card, so the only card of another character cannot be taken.
        if (!CardCanBeTakenFromItsCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier))
        {
            return false;
        }

        // The card is reset as it leaves its zone, and if another character holds it, it lets go of it now.
        DetachCardFromOtherCharacter(gameCard.GlobalId, gameCharacter.CharacterIdentifier);
        if (!gameCharacterRepository.AddDigivolutionCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId, index))
        {
            return false;
        }

        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        return MoveCard(gameCard.GlobalId, characterLocation | Location.DigivolutionCard);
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
            TriggerEvents = [TriggerEvent.ToHand],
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
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token)
            .ToList();
        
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
    /// <param name="facing">
    /// How the cards are placed. <see cref="CardFacing.Default"/> uses the default of the security stack (face-down);
    /// the other values override it as soon as each card has moved, before <see cref="TriggerEvent.SecurityAdded"/> fires.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of cards placed in security.</returns>
    public async Task<int> AddToSecurity(
        IEnumerable<GameCard> cardsToAdd,
        Reason eventReason = Reason.None,
        int index = 0,
        CardFacing facing = CardFacing.Default,
        CancellationToken cancellationToken = default)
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
            TriggerEvents = [TriggerEvent.SecurityAdded],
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
        foreach (var moved in successfullyMoved)
        {
            // The zone's default was set by the move. A caller-chosen facing replaces it before any trigger can see the card.
            ApplyFacing(moved.GameCard.GlobalId, facing);
        }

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
        SetDefaultFaceUp(gameCard.GlobalId, location);
        return gameCard.GlobalId;
    }

    public int LinkCardsToCharacter(IEnumerable<GameCard> cardsToLink, GameCharacter character)
    {
        // Do not trigger 'when linked' effects because, that should be done via the procedure instead.
        var characterLocation = gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier);
        var count = 0;
        foreach (var card in cardsToLink)
        {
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
        // Materialised, so each card is only moved once.
        var successfullyMoved = cardsToTrash.Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Trash)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token)
            .ToList();

        var movedCards = successfullyMoved.Select(mr => mr.GameCard.GlobalId);
        cardsMovedSinceLastStackResolved.AddRange(movedCards);

        return successfullyMoved.Count;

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
    /// Moving a card moves only that card: the only card of another character, on the field or still playing, cannot be taken from it.
    /// Cards that belong to no other character, or to one that is already removed, can be taken.
    /// </summary>
    private bool CardCanBeTakenFromItsCharacter(GameCardId cardId, GameCharacterId intoCharacterId)
    {
        var owner = gameCharacterRepository.GetCharacterFromCard(cardId);
        if (owner is null || owner.CharacterIdentifier == intoCharacterId)
        {
            return true;
        }

        var ownerIsOnFieldOrPlaying = (gameFieldRepository.GetCharacterLocation(owner.CharacterIdentifier) & (Location.Field | Location.Playing)) != 0;
        return !(ownerIsOnFieldOrPlaying && owner.TopCard == cardId && owner.DigivolutionCards.Count == 0);
    }

    /// <summary>
    /// Detaches a card from wherever it is, ready to be added to another character. Unless the card already belongs to
    /// <paramref name="intoCharacterId"/>, it is reset as leaving its zone (LeaveZone), its field id is cleared and it is marked as moved.
    /// If another character holds the card, it is also removed from that character's stack, the same removal
    /// <see cref="MoveCardBetweenZones"/> makes when it moves a card out of a character. If it was the top card, the next
    /// card becomes the top card, and its location is updated to match.
    /// </summary>
    private void DetachCardFromOtherCharacter(GameCardId cardId, GameCharacterId intoCharacterId)
    {
        var owner = gameCharacterRepository.GetCharacterFromCard(cardId);
        if (owner is not null && owner.CharacterIdentifier == intoCharacterId)
        {
            return;
        }

        // As the card is being moved and treated as a new card, we need to reset its state.
        resetService.ResetEventForCards([cardId], ResetEvent.LeaveZone);
        gameCardRepository.ResetFieldId(cardId);
        cardsMovedSinceLastStackResolved.Add(cardId);
        if (owner is null)
        {
            return;
        }

        if (owner.TopCard == cardId)
        {
            RemoveTopCardAndPromoteNext(owner);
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

    /// <summary>
    /// Removes the top card of a character that has digivolution cards. The first digivolution card becomes the top card,
    /// and its location is updated to say so, as it is no longer a digivolution card.
    /// </summary>
    private void RemoveTopCardAndPromoteNext(GameCharacter character)
    {
        if (gameCharacterRepository.RemoveTopCard(character.CharacterIdentifier) is null)
        {
            return;
        }

        var characterLocation = gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & (Location.Field | Location.Playing);
        if (characterLocation != Location.Unknown)
        {
            MoveCard(character.TopCard, characterLocation | Location.TopCard);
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
               gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Removed);
    }

    /// <summary>
    /// Moves a card between zones.
    /// </summary>
    /// <param name="gameCard">The card to move between zones.</param>
    /// <param name="newLocation">The location to move the card to.</param>
    /// <param name="locationIndex">The index of the card in the zone it will be added to.</param>
    /// <returns>If the card was successfully moved.</returns>
    private MovedStatus MoveCardBetweenZones(GameCard gameCard, Location newLocation, int locationIndex = FieldIndex.Last)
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
        // A character that is still being played holds its cards the same way a character on the field does.
        var characterIsPlaying = character is not null
            && gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing);
        if (character?.TopCard == gameCard.GlobalId && character.DigivolutionCards.Count == 0 && (characterLocation is not Location.Unknown || characterIsPlaying))
        {
            return MovedStatus.NotMoved;
        }

        // Check that the card was moved, if it wasn't then we couldn't do anything.
        var result = MoveCard(gameCard.GlobalId, newLocation, locationIndex)
            ? MovedStatus.Moved
            : MovedStatus.NotMoved;
        if (result is MovedStatus.NotMoved || character is null)
        {
            return result;
        }

        // If the card currently belongs to a character, we need to remove it from the character.
        if (characterLocation is not Location.Unknown || characterIsPlaying)
        {
            if (character.TopCard == gameCard.GlobalId)
            {
                // As the MoveCharacterOutOfField method does not call this method, it is safe to simply remove the character
                // from the game. As if a character is already removed, this is a repeated call to move the card again.
                RemoveTopCardAndPromoteNext(character);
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

    private bool MoveCard(GameCardId cardId, Location newLocation, int index = FieldIndex.Last)
    {
        var oldLocation = gameFieldRepository.GetCardLocation(cardId);
        var moved = gameFieldRepository.MoveCard(cardId, newLocation, index);
        if (!moved)
        {
            return false;
        }

        if (GetZone(oldLocation) != GetZone(newLocation))
        {
            if (!gameCardRepository.ResetFieldId(cardId))
            {
                throw new InvalidGameOperationException($"Could not reset the field identifier for card {cardId} after moving it.");
            }

            // As soon as the card enters a new zone, it takes that zone's default face-up state.
            SetDefaultFaceUp(cardId, newLocation);
        }

        return true;
    }

    /// <summary>
    /// Applies the facing a caller asked for to a card that has just moved. <see cref="CardFacing.Default"/> keeps the zone's default,
    /// which the move has already set.
    /// </summary>
    private void ApplyFacing(GameCardId cardId, CardFacing facing)
    {
        if (facing is CardFacing.Default)
        {
            return;
        }

        if (!gameCardRepository.SetFaceUp(cardId, facing is CardFacing.FaceUp))
        {
            throw new InvalidGameOperationException($"Could not set the face-up state for card {cardId} after moving it.");
        }
    }

    /// <summary>
    /// Sets a card to the default face-up state of the zone it entered (see <see cref="LocationExtensions.GetDefaultFaceUp"/>).
    /// A location without a default leaves the card as it is.
    /// </summary>
    private void SetDefaultFaceUp(GameCardId cardId, Location location)
    {
        if (location.GetDefaultFaceUp() is { } isFaceUp && !gameCardRepository.SetFaceUp(cardId, isFaceUp))
        {
            throw new InvalidGameOperationException($"Could not set the face-up state for card {cardId} after moving it.");
        }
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