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

        // If the card is not moving between the same character, then we need to fire off all LeaveZone reset events.
        var existingCharacter = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId)?.CharacterIdentifier;
        if (existingCharacter is null || existingCharacter.Value != gameCharacter.CharacterIdentifier)
        {
            resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
            gameCardRepository.ResetFieldId(gameCard.GlobalId);
            cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        }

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
        RefreshAppliedEffects();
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

        var existingCharacter = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId)?.CharacterIdentifier;
        if (existingCharacter is null || existingCharacter.Value != gameCharacter.CharacterIdentifier)
        {
            resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
            gameCardRepository.ResetFieldId(gameCard.GlobalId);
            cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        }

        if (!gameCharacterRepository.AddBottomDigivolutionCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId))
        {
            return false;
        }

        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        var moved = MoveCard(gameCard.GlobalId, characterLocation | Location.DigivolutionCard);
        RefreshAppliedEffects();
        return moved;
    }
    public int AddToHand(IEnumerable<GameCard> cardsToReturn, Reason eventReason = Reason.None)
    {
        var successfullyMoved = cardsToReturn.Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Hand)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token);
        
        var movedCards = successfullyMoved.Select(mr => mr.GameCard.GlobalId);
        cardsMovedSinceLastStackResolved.AddRange(movedCards);
        RefreshAppliedEffects();

        return successfullyMoved.Count();

        // TODO: Trigger events fired from adding to hand.
        // TODO: Reset with ResetEvent.LeaveZone for all cards trashed. This must be done *after* triggering effects.
    }

    /// <summary>
    /// Places a card into its controller's security stack at <paramref name="index"/>.
    /// </summary>
    /// <remarks>
    /// If the card is a character's top card and the character has digivolution cards, the next card becomes the character's top card
    /// and the character stays on the field. A character's only card cannot be moved this way. Fires <see cref="TriggerEvent.SecurityAdded"/>
    /// once the card has moved. No interrupt window is opened yet, so effects cannot replace this move.
    /// </remarks>
    /// <param name="gameCard">The card to place in security.</param>
    /// <param name="index">0 is the top of the stack; a negative number or one past the end is the bottom.</param>
    /// <param name="eventReason">The reason for the move. If none, the currently activating ability's reason is used.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if the card was placed in security.</returns>
    public async Task<bool> AddCardToSecurity(GameCard gameCard, int index, Reason eventReason, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var securityEvent = new EventProperties
        {
            EventReason = eventReason > Reason.None ? eventReason : reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [gameCard.GlobalId],
            TargetCharacters = [],
            TargetPlayer = gameFieldRepository.GetCardController(gameCard.GlobalId),
            TriggerEvent = TriggerEvent.SecurityAdded,
        };

        // An effect that stops the card moving to security wins. Check before any state is written.
        // TODO: Decide whether ImmuneToEffect on the card's character should also stop a move caused by an effect.
        if (!CanCardBeAffectedByAction(gameCard, securityEvent, AppliedEffect.CannotMoveToSecurity))
        {
            return false;
        }

        var character = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId);
        bool moved;
        if (character is not null && character.TopCard == gameCard.GlobalId)
        {
            // Taking the top card of a stack reveals the next card and the character stays on the field.
            // A character's only card cannot leave without the character leaving, which is not what this action does.
            if (character.DigivolutionCards.Count == 0)
            {
                return false;
            }

            var characterLocation = gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & Location.Field;
            var removedTopCard = gameCharacterRepository.RemoveTopCard(character.CharacterIdentifier);
            if (removedTopCard is null)
            {
                return false;
            }

            // The card that was the first digivolution card is now the top card of the stack.
            var newTopCard = gameCharacterRepository.GetTopCard(character.CharacterIdentifier)
                ?? throw new InvalidGameStateException($"Character {character.CharacterIdentifier} has no top card after its top card was removed.");
            MoveCard(newTopCard, characterLocation | Location.TopCard);

            moved = MoveCard(removedTopCard.Value, Location.Security, index);
            resetService.ResetEventForCards([removedTopCard.Value], ResetEvent.LeaveZone);
        }
        else
        {
            moved = MoveCardBetweenZones(gameCard, Location.Security, index) is MovedStatus.Moved or MovedStatus.Token;
        }

        if (!moved)
        {
            return false;
        }

        cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        RefreshAppliedEffects();
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(securityEvent);
        return true;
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
        var successfullyMoved = cardsToTrash.Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Trash)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token);

        var movedCards = successfullyMoved.Select(mr => mr.GameCard.GlobalId);
        cardsMovedSinceLastStackResolved.AddRange(movedCards);
        RefreshAppliedEffects();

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
                gameCharacterRepository.Remove(character.CharacterIdentifier);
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
        var moved = securityIndex is { } index && (newLocation & ~Location.Field) == Location.Security
            ? gameFieldRepository.MoveCardToSecurity(cardId, index)
            : gameFieldRepository.MoveCard(cardId, newLocation);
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